using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Ordering.Checkout;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

/// <summary>g5-19: ödeme sonucu işleyicisinin kuralları (sorun 4a ve 4b dahil) sahte arayüzlerle.</summary>
public sealed class OrderingPaymentOutcomeHandlerTests
{
    private static readonly DateTimeOffset PaidAt = new(2026, 12, 18, 11, 0, 0, TimeSpan.Zero);

    private sealed class Scenario
    {
        public CheckoutFacadeTests.FakeOrderRepository Orders { get; } = new();
        public FakeStock Stock { get; } = new();
        public FakeCartWriter Cart { get; } = new();

        public OrderingPaymentOutcomeHandler CreateHandler() => new(Orders, Stock, Cart, new NoCustomOrders());

        public Order AddOrder(int quantity = 1)
        {
            var order = CheckoutFacadeTests.CreatePendingOrder(Guid.NewGuid(), quantity);
            Orders.Pending.Add(order);
            return order;
        }
    }

    [Fact]
    public async Task Successful_payment_decreases_stock_marks_paid_and_clears_cart()
    {
        var s = new Scenario();
        var order = s.AddOrder(quantity: 2);

        var result = await s.CreateHandler().HandleAsync(order.Id, true, PaidAt);

        Assert.Equal(PaymentOutcomeKind.Approved, result.Kind);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(PaidAt, order.PaidAt);
        var decreased = Assert.Single(s.Stock.Calls);
        Assert.Equal(2, Assert.Single(decreased).Quantity);
        Assert.Equal([order.UserId], s.Cart.ClearedUsers);
        Assert.Contains(order.DomainEvents, e => e is OrderPaid);
    }

    [Fact]
    public async Task Failed_payment_keeps_order_pending_and_cart_untouched()
    {
        var s = new Scenario();
        var order = s.AddOrder();

        var result = await s.CreateHandler().HandleAsync(order.Id, false, PaidAt);

        Assert.Equal(PaymentOutcomeKind.Failed, result.Kind);
        Assert.Equal("payment-failed", result.Reason);
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Null(order.PaidAt);
        Assert.Empty(s.Stock.Calls);
        Assert.Empty(s.Cart.ClearedUsers);
    }

    [Fact]
    public async Task Issue_4a_out_of_stock_on_success_requires_refund_and_cancels_order_with_paid_at()
    {
        var s = new Scenario();
        var order = s.AddOrder();
        s.Stock.Succeeds = false;

        var result = await s.CreateHandler().HandleAsync(order.Id, true, PaidAt);

        Assert.Equal(PaymentOutcomeKind.RefundRequired, result.Kind);
        Assert.Equal("out-of-stock-refunded", result.Reason);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(PaidAt, order.PaidAt);
        Assert.Empty(s.Cart.ClearedUsers);
        Assert.DoesNotContain(order.DomainEvents, e => e is OrderPaid);
    }

    [Fact]
    public async Task Issue_4b_success_for_cancelled_order_requires_refund_without_touching_stock()
    {
        var s = new Scenario();
        var order = s.AddOrder();
        Assert.True(order.Cancel().IsSuccess);

        var result = await s.CreateHandler().HandleAsync(order.Id, true, PaidAt);

        Assert.Equal(PaymentOutcomeKind.RefundRequired, result.Kind);
        Assert.Equal("cancelled-order-refunded", result.Reason);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(PaidAt, order.PaidAt);
        Assert.Empty(s.Stock.Calls);
        Assert.Empty(s.Cart.ClearedUsers);
    }

    [Fact]
    public async Task Unknown_order_fails_with_order_not_found()
    {
        var s = new Scenario();

        var result = await s.CreateHandler().HandleAsync(Guid.NewGuid(), true, PaidAt);

        Assert.Equal(PaymentOutcomeKind.Failed, result.Kind);
        Assert.Equal("order-not-found", result.Reason);
        Assert.Empty(s.Stock.Calls);
    }

    private sealed class FakeStock : ICatalogStock
    {
        public bool Succeeds { get; set; } = true;

        public List<IReadOnlyCollection<StockDecreaseItem>> Calls { get; } = [];

        public Task IncreaseAsync(IReadOnlyCollection<StockDecreaseItem> items, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> TryDecreaseAsync(IReadOnlyCollection<StockDecreaseItem> items, CancellationToken cancellationToken = default)
        {
            Calls.Add(items);
            return Task.FromResult(Succeeds);
        }
    }

    private sealed class NoCustomOrders : EsraAtolye.Application.Tailoring.CustomOrders.ICustomOrderPayment
    {
        public Task<EsraAtolye.Domain.Common.Result> MarkPaidAsync(
            Guid customOrderId,
            Guid orderId,
            Guid paidBy,
            EsraAtolye.Application.Tailoring.CustomOrders.PaidShippingAddress shippingAddress,
            DateTimeOffset now,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(EsraAtolye.Domain.Common.Result.Failure(EsraAtolye.Domain.Tailoring.TailoringErrors.CustomOrderNotFound));
    }

    private sealed class FakeCartWriter : ICartWriter
    {
        public Task RemoveCustomOrderItemsAsync(Guid userId, IReadOnlyCollection<Guid> customOrderIds, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public List<Guid> ClearedUsers { get; } = [];

        public Task ClearUserCartAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ClearedUsers.Add(userId);
            return Task.CompletedTask;
        }
    }
}
