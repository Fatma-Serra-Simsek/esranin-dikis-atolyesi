using EsraAtolye.Domain.Payments;

namespace EsraAtolye.UnitTests.Payments;

public sealed class PaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreatePending_sets_Pending_and_items()
    {
        var orderId = Guid.NewGuid();
        var payment = Payment.CreatePending(
            orderId,
            "iyzico",
            1090.00m,
            [
                new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 1000m),
                new PaymentItemDraft(PaymentItemType.Shipping, "shipping-1", 90m)
            ],
            Now);

        Assert.Equal(orderId, payment.OrderId);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(2, payment.Items.Count);
    }

    [Fact]
    public void MarkSucceeded_populates_transaction_ids_and_allows_refund_and_partial_refund()
    {
        var payment = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            1090.00m,
            [
                new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 1000m),
                new PaymentItemDraft(PaymentItemType.Shipping, "shipping-1", 90m)
            ],
            Now);

        var ok = payment.MarkSucceeded(
            "pay_123",
            new Dictionary<string, string>
            {
                ["item-1"] = "tx_1",
                ["shipping-1"] = "tx_2"
            });

        Assert.True(ok.IsSuccess);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal("tx_1", payment.Items.Single(i => i.ItemRef == "item-1").TransactionId);

        Assert.True(payment.MarkItemRefunded("tx_1", Now.AddMinutes(1)).IsSuccess);
        Assert.Equal(PaymentStatus.PartiallyRefunded, payment.Status);

        Assert.True(payment.MarkRefunded(Now.AddMinutes(2)).IsSuccess);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.All(payment.Items, i => Assert.NotNull(i.RefundedAt));
    }

    [Fact]
    public void Cannot_refund_pending_or_failed_payment()
    {
        var payment = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);

        Assert.True(payment.MarkRefunded(Now).IsFailure);
        Assert.True(payment.MarkFailed("pay_fail").IsSuccess);
        Assert.True(payment.MarkRefunded(Now).IsFailure);
    }

    [Fact]
    public void Failed_refund_can_be_retried_and_keeps_outcome_reason()
    {
        var payment = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);

        Assert.True(payment.MarkRefundFailed().IsFailure);
        Assert.True(payment.MarkSucceeded("pay_1").IsSuccess);
        payment.RecordOutcomeReason("  refund-pending  ");

        Assert.True(payment.MarkRefundFailed().IsSuccess);
        Assert.Equal(PaymentStatus.RefundFailed, payment.Status);
        Assert.Equal("refund-pending", payment.OutcomeReason);

        Assert.True(payment.MarkRefunded(Now).IsSuccess);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
    }
}
