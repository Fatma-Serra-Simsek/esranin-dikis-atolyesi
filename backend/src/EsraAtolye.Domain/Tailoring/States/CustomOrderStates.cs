using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring.States;

/// <summary>Teklif bekliyor: teklif verilebilir ya da iptal edilebilir.</summary>
public sealed class AwaitingQuoteState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.AwaitingQuote;

    public override Result<Quote> ProvideQuote(CustomOrder order, QuoteDraft draft, Guid changedBy, DateTimeOffset now) =>
        order.AddQuoteAndTransition(draft, changedBy, now);

    public override Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Cancelled, changedBy, now);
}

/// <summary>Teklif verildi: teklif yenilenebilir, onaylanabilir, reddedilebilir, süresi dolabilir ya da iptal edilebilir.</summary>
public sealed class QuotedState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Quoted;

    public override Result<Quote> ProvideQuote(CustomOrder order, QuoteDraft draft, Guid changedBy, DateTimeOffset now) =>
        order.AddQuoteAndTransition(draft, changedBy, now);

    public override Result Approve(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.LatestQuote is { } quote && quote.IsExpiredAt(now)
            ? Result.Failure(TailoringErrors.QuoteExpired)
            : order.TransitionTo(CustomOrderStatus.Approved, changedBy, now);

    public override Result Reject(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Rejected, changedBy, now);

    public override Result Expire(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.LatestQuote is { } quote && quote.IsExpiredAt(now)
            ? order.TransitionTo(CustomOrderStatus.Expired, changedBy, now)
            : Result.Failure(TailoringErrors.QuoteNotExpired);

    public override Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Cancelled, changedBy, now);
}

/// <summary>Onaylandı: ödenebilir ya da iptal edilebilir.</summary>
public sealed class ApprovedState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Approved;

    public override Result MarkPaid(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Paid, changedBy, now);

    public override Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Cancelled, changedBy, now);
}

/// <summary>Ödendi: kesime başlanabilir ya da iptal edilebilir.</summary>
public sealed class PaidState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Paid;

    public override Result StartCutting(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Cutting, changedBy, now);

    public override Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Cancelled, changedBy, now);
}

/// <summary>Kesimde: dikime geçilebilir. Bu noktadan sonra iptal yoktur (BR-06).</summary>
public sealed class CuttingState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Cutting;

    public override Result StartSewing(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Sewing, changedBy, now);
}

/// <summary>Dikimde: takip numarasıyla kargoya verilebilir.</summary>
public sealed class SewingState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Sewing;

    public override Result Ship(CustomOrder order, string? trackingNo, Guid changedBy, DateTimeOffset now) =>
        string.IsNullOrWhiteSpace(trackingNo)
            ? Result.Failure(TailoringErrors.TrackingNoRequired)
            : order.ShipWith(trackingNo, changedBy, now);
}

/// <summary>Kargoda: tamamlanabilir.</summary>
public sealed class ShippedState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Shipped;

    public override Result Complete(CustomOrder order, Guid changedBy, DateTimeOffset now) =>
        order.TransitionTo(CustomOrderStatus.Completed, changedBy, now);
}

/// <summary>Tamamlandı: son durum, hiçbir işleme izin vermez.</summary>
public sealed class CompletedState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Completed;
}

/// <summary>Reddedildi: son durum.</summary>
public sealed class RejectedState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Rejected;
}

/// <summary>İptal: son durum.</summary>
public sealed class CancelledState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Cancelled;
}

/// <summary>Süresi doldu: son durum.</summary>
public sealed class ExpiredState : CustomOrderStateBase
{
    public override CustomOrderStatus Status => CustomOrderStatus.Expired;
}

/// <summary>Durum değerinden durum nesnesini üretir (veritabanından yüklenince de); geçiş kontrolü burada yapılmaz.</summary>
public static class CustomOrderStateRegistry
{
    private static readonly IReadOnlyDictionary<CustomOrderStatus, ICustomOrderState> States =
        new ICustomOrderState[]
        {
            new AwaitingQuoteState(),
            new QuotedState(),
            new ApprovedState(),
            new PaidState(),
            new CuttingState(),
            new SewingState(),
            new ShippedState(),
            new CompletedState(),
            new RejectedState(),
            new CancelledState(),
            new ExpiredState()
        }.ToDictionary(s => s.Status);

    public static ICustomOrderState For(CustomOrderStatus status) => States[status];
}
