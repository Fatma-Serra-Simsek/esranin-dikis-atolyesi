using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring.States;

/// <summary>Ortak temel sınıf: izin verilmeyen her işlemde Tailoring.InvalidStatusTransition döner.</summary>
public abstract class CustomOrderStateBase : ICustomOrderState
{
    public abstract CustomOrderStatus Status { get; }

    public virtual Result<Quote> ProvideQuote(CustomOrder order, QuoteDraft draft, Guid changedBy, DateTimeOffset now) =>
        Result.Failure<Quote>(TailoringErrors.InvalidStatusTransition);

    public virtual Result Approve(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result Reject(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result Expire(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result Cancel(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result MarkPaid(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result StartCutting(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result StartSewing(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result Ship(CustomOrder order, string? trackingNo, Guid changedBy, DateTimeOffset now) => Invalid();

    public virtual Result Complete(CustomOrder order, Guid changedBy, DateTimeOffset now) => Invalid();

    private static Result Invalid() => Result.Failure(TailoringErrors.InvalidStatusTransition);
}
