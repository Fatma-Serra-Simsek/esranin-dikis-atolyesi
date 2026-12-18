using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Payments;

public sealed record PaymentItemDraft(PaymentItemType ItemType, string ItemRef, decimal Amount);

public sealed class PaymentItem : Entity<Guid>
{
    private PaymentItem()
    {
    }

    private PaymentItem(
        Guid id,
        Guid paymentId,
        PaymentItemType itemType,
        string itemRef,
        decimal amount) : base(id)
    {
        PaymentId = paymentId;
        ItemType = itemType;
        ItemRef = itemRef;
        Amount = amount;
    }

    public Guid PaymentId { get; private set; }

    public PaymentItemType ItemType { get; private set; }

    public string ItemRef { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public string? TransactionId { get; private set; }

    public DateTimeOffset? RefundedAt { get; private set; }

    internal static PaymentItem Create(Guid paymentId, PaymentItemDraft draft)
    {
        Guard.AgainstNullOrEmpty(paymentId);
        Guard.AgainstNullOrEmpty(draft.ItemRef);
        Guard.AgainstNegative(draft.Amount);

        return new PaymentItem(
            Guid.NewGuid(),
            paymentId,
            draft.ItemType,
            draft.ItemRef.Trim(),
            decimal.Round(draft.Amount, 2, MidpointRounding.AwayFromZero));
    }

    internal void SetTransactionId(string transactionId)
    {
        if (!string.IsNullOrWhiteSpace(transactionId))
        {
            TransactionId = transactionId.Trim();
        }
    }

    internal void MarkRefunded(DateTimeOffset refundedAt)
    {
        RefundedAt ??= refundedAt;
    }
}
