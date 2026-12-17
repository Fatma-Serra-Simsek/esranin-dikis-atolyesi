using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed record OrderPaid(
    Guid OrderId,
    string OrderNo,
    Guid UserId,
    decimal Total,
    DateTimeOffset OccurredAt) : IDomainEvent;
