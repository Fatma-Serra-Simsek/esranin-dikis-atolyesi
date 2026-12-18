using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Api.Ordering;

public sealed record ShippingAddressResponse(
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine)
{
    public static ShippingAddressResponse FromValueObject(ShippingAddress address) =>
        new(address.FullName, address.Phone, address.City, address.District, address.AddressLine);
}

public sealed record OrderItemResponse(
    string Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    string ProductName,
    string? Size,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal)
{
    public static OrderItemResponse FromDto(OrderItemDto dto) =>
        new(
            dto.Kind.ToString(),
            dto.ProductVariantId,
            dto.CustomOrderId,
            dto.ProductName,
            dto.Size,
            dto.UnitPrice,
            dto.Quantity,
            dto.LineTotal);
}

public sealed record OrderSummaryResponse(
    Guid Id,
    string OrderNo,
    string Status,
    decimal Total,
    int ItemCount,
    IReadOnlyList<string> ProductNames,
    DateTimeOffset CreatedAt)
{
    public static OrderSummaryResponse FromDto(OrderSummaryDto dto) =>
        new(
            dto.Id,
            dto.OrderNo,
            dto.Status.ToString(),
            dto.Total,
            dto.ItemCount,
            dto.ProductNames,
            dto.CreatedAt);
}

public sealed record OrderPageResponse(
    IReadOnlyList<OrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static OrderPageResponse FromDto(PagedResult<OrderSummaryDto> paged) =>
        new(
            paged.Items.Select(OrderSummaryResponse.FromDto).ToArray(),
            paged.Page,
            paged.PageSize,
            paged.TotalCount);
}

public sealed record OrderDetailResponse(
    Guid Id,
    string OrderNo,
    string Status,
    string ShippingMode,
    IReadOnlyList<OrderItemResponse> Items,
    decimal Subtotal,
    decimal ShippingFee,
    decimal Total,
    ShippingAddressResponse ShippingAddress,
    string? TrackingNo,
    DateTimeOffset CreatedAt)
{
    public static OrderDetailResponse FromDto(OrderDetailDto dto) =>
        new(
            dto.Id,
            dto.OrderNo,
            dto.Status.ToString(),
            dto.ShippingMode.ToString(),
            dto.Items.Select(OrderItemResponse.FromDto).ToArray(),
            dto.Subtotal,
            dto.ShippingFee,
            dto.Total,
            ShippingAddressResponse.FromValueObject(dto.ShippingAddress),
            dto.TrackingNo,
            dto.CreatedAt);
}
