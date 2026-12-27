using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Teklif talebi gönderildi (Esra'ya e-posta g7-05'te bağlanır).</summary>
public sealed record QuoteRequested(
    Guid CustomOrderId,
    string OrderNo,
    Guid UserId,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Atölye teklif verdi ya da teklifi yeniledi.</summary>
public sealed record QuoteProvided(
    Guid CustomOrderId,
    string OrderNo,
    Guid UserId,
    Guid QuoteId,
    decimal Price,
    DateTimeOffset ValidUntil,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Özel siparişin durumu değişti. Shipped geçişinde kargo takip numarası da taşınır (g7-03).</summary>
public sealed record CustomOrderStatusChanged(
    Guid CustomOrderId,
    string OrderNo,
    Guid UserId,
    CustomOrderStatus FromStatus,
    CustomOrderStatus ToStatus,
    Guid ChangedBy,
    DateTimeOffset OccurredAt,
    string? TrackingNo = null) : IDomainEvent;
