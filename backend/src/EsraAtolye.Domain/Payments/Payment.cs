using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Payments;

public sealed class Payment : AggregateRoot<Guid>
{
    private readonly List<PaymentItem> _items = [];

    private Payment()
    {
    }

    private Payment(
        Guid id,
        Guid orderId,
        string provider,
        decimal amount,
        DateTimeOffset createdAt) : base(id)
    {
        OrderId = orderId;
        Provider = provider;
        Amount = amount;
        Status = PaymentStatus.Pending;
        CreatedAt = createdAt;
    }

    /// <summary>Ordering.orders.id bağı; veritabanında FK yoktur.</summary>
    public Guid OrderId { get; private set; }

    public string Provider { get; private set; } = string.Empty;

    public string? ProviderPaymentId { get; private set; }

    /// <summary>Sağlayıcının ödeme formu token'ı; geri dönüşte conversationId gelmezse ödeme bununla bulunur.</summary>
    public string? ProviderToken { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    /// <summary>Ödeme onaylanmadıysa sonuç sayfasına giden sebep (ör. out-of-stock-refunded).</summary>
    public string? OutcomeReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<PaymentItem> Items => _items;

    public static Payment CreatePending(
        Guid orderId,
        string provider,
        decimal amount,
        IEnumerable<PaymentItemDraft> items,
        DateTimeOffset createdAt,
        Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(orderId);
        Guard.AgainstNullOrEmpty(provider);
        Guard.AgainstNegative(amount);
        ArgumentNullException.ThrowIfNull(items);

        var paymentId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        var payment = new Payment(
            paymentId,
            orderId,
            provider.Trim(),
            decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            createdAt);

        foreach (var draft in items)
        {
            payment._items.Add(PaymentItem.Create(paymentId, draft));
        }

        return payment;
    }

    public Result MarkSucceeded(
        string? providerPaymentId,
        IReadOnlyDictionary<string, string>? transactionIdsByItemRef = null)
    {
        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(PaymentsErrors.InvalidStatusTransition);
        }

        Status = PaymentStatus.Succeeded;
        ProviderPaymentId = string.IsNullOrWhiteSpace(providerPaymentId) ? null : providerPaymentId.Trim();

        if (transactionIdsByItemRef is not null)
        {
            foreach (var item in _items)
            {
                if (transactionIdsByItemRef.TryGetValue(item.ItemRef, out var txId))
                {
                    item.SetTransactionId(txId);
                }
            }
        }

        return Result.Success();
    }

    public Result MarkFailed(string? providerPaymentId = null)
    {
        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(PaymentsErrors.InvalidStatusTransition);
        }

        Status = PaymentStatus.Failed;
        ProviderPaymentId = string.IsNullOrWhiteSpace(providerPaymentId) ? null : providerPaymentId.Trim();
        return Result.Success();
    }

    public const int OutcomeReasonMaxLength = 100;

    public void SetProviderToken(string? token) =>
        ProviderToken = string.IsNullOrWhiteSpace(token) ? null : token.Trim();

    public void RecordOutcomeReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            OutcomeReason = null;
            return;
        }

        var trimmed = reason.Trim();
        OutcomeReason = trimmed.Length > OutcomeReasonMaxLength ? trimmed[..OutcomeReasonMaxLength] : trimmed;
    }

    /// <summary>Sağlayıcıdaki iade başarısız oldu; para müşteriye dönmedi ve elle iade gerekir.</summary>
    public Result MarkRefundFailed()
    {
        if (Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded))
        {
            return Result.Failure(PaymentsErrors.InvalidStatusTransition);
        }

        Status = PaymentStatus.RefundFailed;
        return Result.Success();
    }

    public Result MarkRefunded(DateTimeOffset refundedAt)
    {
        if (Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded or PaymentStatus.RefundFailed))
        {
            return Result.Failure(PaymentsErrors.InvalidStatusTransition);
        }

        Status = PaymentStatus.Refunded;
        foreach (var item in _items)
        {
            item.MarkRefunded(refundedAt);
        }

        return Result.Success();
    }

    public Result MarkItemRefunded(string transactionId, DateTimeOffset refundedAt)
    {
        Guard.AgainstNullOrEmpty(transactionId);

        if (Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded or PaymentStatus.RefundFailed))
        {
            return Result.Failure(PaymentsErrors.InvalidStatusTransition);
        }

        var item = _items.FirstOrDefault(i =>
            string.Equals(i.TransactionId, transactionId.Trim(), StringComparison.Ordinal));
        if (item is null)
        {
            return Result.Failure(PaymentsErrors.InvalidCallback);
        }

        item.MarkRefunded(refundedAt);
        Status = _items.All(i => i.RefundedAt.HasValue)
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;

        return Result.Success();
    }
}
