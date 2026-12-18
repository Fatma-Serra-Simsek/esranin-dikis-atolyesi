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
}
