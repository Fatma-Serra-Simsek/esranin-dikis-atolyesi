using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed record OrderPaid(
    Guid OrderId,
    string OrderNo,
    Guid UserId,
    decimal Total,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>
/// Siparişin hazır ürün kısmının durumu değişti (g7-03). WithCustomOrder: Together siparişinde özel dikimle birlikte
/// kargolandı (müşteriye ayrı e-posta gitmez). RefundedAmount yalnızca iptalde doludur.
/// </summary>
public sealed record OrderStatusChanged(
    Guid OrderId,
    string OrderNo,
    Guid UserId,
    OrderStatus FromStatus,
    OrderStatus ToStatus,
    string? TrackingNo,
    bool WithCustomOrder,
    decimal? RefundedAmount,
    DateTimeOffset OccurredAt) : IDomainEvent;
