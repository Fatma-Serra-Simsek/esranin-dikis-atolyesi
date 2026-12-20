using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring.States;

/// <summary>
/// Özel siparişin bir durumu (State deseni; FR-5.5, BR-04, BR-05, BR-06). Her işlem için bir metot vardır;
/// her durum yalnızca kendi izinli işlemlerini geçerli kılar, diğerleri Tailoring.InvalidStatusTransition döner.
/// İşlemi yapanın kimliği ve zaman metoda verilir.
/// </summary>
public interface ICustomOrderState
{
    CustomOrderStatus Status { get; }

    Result<Quote> ProvideQuote(CustomOrder order, QuoteDraft draft, Guid changedBy, DateTimeOffset now);

    Result Approve(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result Reject(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result Expire(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result MarkPaid(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result StartCutting(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result StartSewing(CustomOrder order, Guid changedBy, DateTimeOffset now);

    Result Ship(CustomOrder order, string? trackingNo, Guid changedBy, DateTimeOffset now);

    Result Complete(CustomOrder order, Guid changedBy, DateTimeOffset now);
}

/// <summary>Teklif bilgileri; geçerlilik süresi dışarıdan verilir.</summary>
public sealed record QuoteDraft(decimal Price, int DeliveryDays, string? Note, DateTimeOffset ValidUntil);
