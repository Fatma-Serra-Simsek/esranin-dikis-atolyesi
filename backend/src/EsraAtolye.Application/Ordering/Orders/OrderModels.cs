using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Orders;

public sealed record OrderItemDto(
    Guid Id,
    OrderItemKind Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    string ProductName,
    string? Size,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNo,
    OrderStatus Status,
    decimal Total,
    int ItemCount,
    IReadOnlyList<string> ProductNames,
    DateTimeOffset CreatedAt);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNo,
    Guid UserId,
    OrderStatus Status,
    ShippingMode ShippingMode,
    IReadOnlyList<OrderItemDto> Items,
    decimal Subtotal,
    decimal ShippingFee,
    decimal Total,
    ShippingAddress ShippingAddress,
    string? TrackingNo,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PaidAt);

public interface IOrderNumberGenerator
{
    Task<string> NextAsync(CancellationToken cancellationToken = default);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> ListPendingByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Özel siparişi kalem olarak içeren ödenmiş siparişler (izlenen), en yeni üstte (g7-03).</summary>
    Task<IReadOnlyList<Order>> ListPaidByCustomOrderIdAsync(Guid customOrderId, CancellationToken cancellationToken = default);

    void Add(Order order);
}

public interface IOrderQueries
{
    Task<PagedResult<OrderSummaryDto>> ListPaidForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OrderDetailDto?> GetDetailForUserAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Panel listesi (g7-03): yalnızca paid_at dolu ve hazır ürün kalemi olan siparişler, durum filtresiyle, en yeni üstte.
    /// </summary>
    Task<PagedResult<OrderDetailDto>> ListForWorkshopAsync(
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Panel özeti (g7-11): hazır ürün kısmı Paid ya da Preparing olan, paid_at dolu ve hazır ürün kalemi olan siparişler.
    /// Yalnızca özel dikim içeren sipariş sayılmaz; o kısım özel sipariş sayısındadır.
    /// </summary>
    Task<int> CountProductOrdersToPrepareAsync(CancellationToken cancellationToken = default);
}
