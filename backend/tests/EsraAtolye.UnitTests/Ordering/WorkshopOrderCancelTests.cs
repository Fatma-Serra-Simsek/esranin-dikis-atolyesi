using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Workshop;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.UnitTests.Ordering;

/// <summary>
/// g7-16: panelde hazır ürün iptali. Önce iade (hazır ürün kalemleri ve boşalan gönderimin kargosu), sonra stok iadesi,
/// iptal ve kayıt; iade başarısızsa hiçbir şey değişmez (G7 ortak kararları, BR-06).
/// </summary>
public sealed class WorkshopOrderCancelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
    private static readonly ShippingAddress Address =
        ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10");

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Log
    {
        public List<string> Steps { get; } = [];
    }

    private sealed class RecordingRefunds(Log log, bool fail = false) : IPaymentRefundService
    {
        public List<(IReadOnlyCollection<Guid> Items, IReadOnlyCollection<string> Shipping)> Calls { get; } = [];

        public HashSet<string> AlreadyRefunded { get; } = [];

        public Task<Result<decimal>> RefundItemsAsync(Guid orderId, IReadOnlyCollection<Guid> orderItemIds,
            IReadOnlyCollection<string> shippingRefs, CancellationToken cancellationToken = default)
        {
            log.Steps.Add("refund");
            Calls.Add((orderItemIds, shippingRefs));
            return Task.FromResult(fail
                ? Result.Failure<decimal>(PaymentsErrors.RefundFailed)
                : Result.Success(690m));
        }

        public Task<IReadOnlySet<string>> GetRefundedItemRefsAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(AlreadyRefunded);
    }

    private sealed class RecordingStock(Log log) : ICatalogStock
    {
        public List<StockDecreaseItem> Increased { get; } = [];

        public Task<bool> TryDecreaseAsync(IReadOnlyCollection<StockDecreaseItem> items, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task IncreaseAsync(IReadOnlyCollection<StockDecreaseItem> items, CancellationToken cancellationToken = default)
        {
            log.Steps.Add("stock");
            Increased.AddRange(items);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingUnitOfWork(Log log) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            log.Steps.Add("save");
            return Task.FromResult(1);
        }

        public void ClearTracker()
        {
        }
    }

    private sealed class OrderReaderOf(CheckoutFacadeTests.FakeOrderRepository repository) : IOrderReader
    {
        public async Task<OrderDetailDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            var o = await repository.GetByIdAsync(orderId, cancellationToken);
            return o is null
                ? null
                : new OrderDetailDto(o.Id, o.OrderNo, o.UserId, o.Status, o.ShippingMode,
                    o.Items.Select(i => new OrderItemDto(i.Id, i.Kind, i.ProductVariantId, i.CustomOrderId, i.ProductName, i.Size,
                        i.UnitPrice, i.Quantity, i.LineTotal)).ToArray(),
                    o.Subtotal, o.ShippingFee, o.Total, o.ShippingAddress, o.TrackingNo, o.CreatedAt, o.PaidAt);
        }
    }

    private static (UpdateWorkshopOrderStatusCommandHandler Handler, Order Order, RecordingRefunds Refunds, RecordingStock Stock, Log Log)
        Setup(ShippingMode mode, bool withCustom, bool refundFails = false, Guid? variantId = null)
    {
        var drafts = new List<OrderItemDraft> { new(OrderItemKind.Product, variantId ?? Guid.NewGuid(), null, "Keten Elbise", "M", 600m, 2) };
        if (withCustom)
        {
            drafts.Add(new OrderItemDraft(OrderItemKind.CustomOrder, null, Guid.NewGuid(), "Özel dikim: Elbise (OZ-2026-000001)", null, 1200m, 1));
        }

        var order = Order.Create("ES-2026-000030", Guid.NewGuid(), mode, 90m, Address, drafts, Now).Value;
        Assert.True(order.MarkPaid(Now).IsSuccess);

        var log = new Log();
        var repository = new CheckoutFacadeTests.FakeOrderRepository();
        repository.Pending.Add(order);
        var refunds = new RecordingRefunds(log, refundFails);
        var stock = new RecordingStock(log);
        var customOrders = new CheckoutFacadeTests.FakeCustomOrders();
        var handler = new UpdateWorkshopOrderStatusCommandHandler(
            repository,
            new OrderReaderOf(repository),
            refunds,
            stock,
            new CustomOrderWaitRule(customOrders, refunds),
            new RecordingUnitOfWork(log),
            new FixedTime());
        return (handler, order, refunds, stock, log);
    }

    [Fact]
    public async Task Refund_happens_before_stock_and_save_and_includes_the_emptied_shipment()
    {
        var variantId = Guid.NewGuid();
        var (handler, order, refunds, stock, log) = Setup(ShippingMode.Together, withCustom: false, variantId: variantId);

        var result = await handler.Handle(new UpdateWorkshopOrderStatusCommand(order.Id, "Cancelled", null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["refund", "stock", "save"], log.Steps);
        var call = Assert.Single(refunds.Calls);
        Assert.Equal(order.Items.Select(i => i.Id), call.Items);
        Assert.Equal(["shipping-0"], call.Shipping);
        Assert.Equal([new StockDecreaseItem(variantId, 2)], stock.Increased);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(690m, Assert.IsType<OrderStatusChanged>(order.DomainEvents.Last()).RefundedAmount);
    }

    [Fact]
    public async Task Failed_refund_changes_nothing()
    {
        var (handler, order, _, stock, log) = Setup(ShippingMode.Together, withCustom: false, refundFails: true);

        var result = await handler.Handle(new UpdateWorkshopOrderStatusCommand(order.Id, "Cancelled", null), CancellationToken.None);

        Assert.Equal("Payments.RefundFailed", result.Error.Code);
        Assert.Equal(["refund"], log.Steps);
        Assert.Empty(stock.Increased);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public async Task Together_shared_shipment_is_kept_while_custom_order_is_active()
    {
        var (handler, order, refunds, _, _) = Setup(ShippingMode.Together, withCustom: true);

        Assert.True((await handler.Handle(new UpdateWorkshopOrderStatusCommand(order.Id, "Cancelled", null), CancellationToken.None)).IsSuccess);

        var call = Assert.Single(refunds.Calls);
        Assert.Equal(order.Items.Where(i => i.Kind == OrderItemKind.Product).Select(i => i.Id), call.Items);
        Assert.Empty(call.Shipping);
    }

    [Fact]
    public async Task Together_shared_shipment_is_refunded_when_custom_item_was_already_refunded()
    {
        var (handler, order, refunds, _, _) = Setup(ShippingMode.Together, withCustom: true);
        refunds.AlreadyRefunded.Add(order.Items.Single(i => i.Kind == OrderItemKind.CustomOrder).Id.ToString());

        Assert.True((await handler.Handle(new UpdateWorkshopOrderStatusCommand(order.Id, "Cancelled", null), CancellationToken.None)).IsSuccess);

        Assert.Equal(["shipping-0"], Assert.Single(refunds.Calls).Shipping);
    }

    [Fact]
    public async Task Separate_product_cancel_refunds_only_the_product_shipment()
    {
        var (handler, order, refunds, _, _) = Setup(ShippingMode.Separate, withCustom: true);

        Assert.True((await handler.Handle(new UpdateWorkshopOrderStatusCommand(order.Id, "Cancelled", null), CancellationToken.None)).IsSuccess);

        Assert.Equal(["shipping-0"], Assert.Single(refunds.Calls).Shipping);
    }
}
