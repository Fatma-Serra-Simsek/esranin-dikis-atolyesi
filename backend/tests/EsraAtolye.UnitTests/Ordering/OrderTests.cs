using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);
    private static readonly ShippingAddress SampleAddress =
        ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10");

    private static OrderItemDraft ProductDraft(decimal price = 500m, int qty = 2) =>
        new(OrderItemKind.Product, Guid.NewGuid(), null, "Keten Elbise", "M", price, qty);

    [Fact]
    public void Create_requires_at_least_one_item()
    {
        var result = Order.Create("ES-2026-000001", Guid.NewGuid(), ShippingMode.Together, 90m, SampleAddress, [], Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Ordering.EmptyOrderItems", result.Error.Code);
    }

    [Fact]
    public void Create_computes_subtotal_and_total_and_starts_in_PendingPayment()
    {
        var result = Order.Create(
            "ES-2026-000001",
            Guid.NewGuid(),
            ShippingMode.Together,
            90.00m,
            SampleAddress,
            [ProductDraft(600.00m, 2)],
            Now);

        Assert.True(result.IsSuccess);
        var order = result.Value;
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Equal(1200.00m, order.Subtotal);
        Assert.Equal(90.00m, order.ShippingFee);
        Assert.Equal(1290.00m, order.Total);
        Assert.Null(order.PaidAt);
    }

    [Fact]
    public void MarkPaid_sets_Paid_and_raises_OrderPaid_event()
    {
        var order = Order.Create(
            "ES-2026-000002",
            Guid.NewGuid(),
            ShippingMode.Together,
            90m,
            SampleAddress,
            [ProductDraft(500m, 1)],
            Now).Value;

        var paidAt = Now.AddMinutes(3);
        var result = order.MarkPaid(paidAt);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(paidAt, order.PaidAt);

        var domainEvent = Assert.Single(order.DomainEvents);
        var paidEvent = Assert.IsType<OrderPaid>(domainEvent);
        Assert.Equal(order.Id, paidEvent.OrderId);
        Assert.Equal(order.OrderNo, paidEvent.OrderNo);
        Assert.Equal(order.UserId, paidEvent.UserId);
        Assert.Equal(590m, paidEvent.Total);
    }

    [Fact]
    public void Invalid_transitions_fail_with_InvalidStatusTransition()
    {
        var order = Order.Create(
            "ES-2026-000003",
            Guid.NewGuid(),
            ShippingMode.Together,
            0m,
            SampleAddress,
            [ProductDraft(1500m, 1)],
            Now).Value;

        Assert.True(order.Cancel().IsSuccess);
        var markPaidAfterCancel = order.MarkPaid(Now.AddMinutes(1));
        Assert.True(markPaidAfterCancel.IsFailure);
        Assert.Equal("Ordering.InvalidStatusTransition", markPaidAfterCancel.Error.Code);

        var cancelAgain = order.Cancel();
        Assert.True(cancelAgain.IsFailure);
        Assert.Equal("Ordering.InvalidStatusTransition", cancelAgain.Error.Code);

        // Refunded payment on Cancelled order is allowed (sorun 4)
        var refunded = order.RecordRefundedPayment(Now.AddMinutes(2));
        Assert.True(refunded.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.NotNull(order.PaidAt);
        Assert.Empty(order.DomainEvents);
    }
}
