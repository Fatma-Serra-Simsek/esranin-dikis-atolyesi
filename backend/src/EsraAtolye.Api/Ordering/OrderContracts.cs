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

public sealed record UpdateOrderStatusRequest(string? Status, string? TrackingNo);

public sealed record WorkshopOrderSummaryResponse(
    Guid Id,
    string OrderNo,
    string Status,
    decimal Total,
    int ItemCount,
    IReadOnlyList<string> ProductNames,
    DateTimeOffset CreatedAt,
    string CustomerName,
    string? TrackingNo,
    string ShippingMode,
    bool WaitingForCustomOrder)
{
    public static WorkshopOrderSummaryResponse FromDto(EsraAtolye.Application.Ordering.Workshop.WorkshopOrderSummaryDto dto) =>
        new(
            dto.Order.Id,
            dto.Order.OrderNo,
            dto.Order.Status.ToString(),
            dto.Order.Total,
            dto.Order.ItemCount,
            dto.Order.ProductNames,
            dto.Order.CreatedAt,
            dto.CustomerName,
            dto.TrackingNo,
            dto.ShippingMode.ToString(),
            dto.WaitingForCustomOrder);
}

public sealed record WorkshopOrderPageResponse(
    IReadOnlyList<WorkshopOrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static WorkshopOrderPageResponse FromDto(PagedResult<EsraAtolye.Application.Ordering.Workshop.WorkshopOrderSummaryDto> paged) =>
        new(paged.Items.Select(WorkshopOrderSummaryResponse.FromDto).ToArray(), paged.Page, paged.PageSize, paged.TotalCount);
}

public sealed record WorkshopOrderCustomerResponse(Guid Id, string FullName, string Email, string? Phone);

/// <summary>WorkshopOrderDetail: OrderDetail alanları, waitingForCustomOrder ve customer (sözleşmede allOf).</summary>
public sealed record WorkshopOrderDetailResponse(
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
    DateTimeOffset CreatedAt,
    bool WaitingForCustomOrder,
    WorkshopOrderCustomerResponse Customer)
{
    public static WorkshopOrderDetailResponse FromDto(EsraAtolye.Application.Ordering.Workshop.WorkshopOrderDetailDto dto)
    {
        var o = OrderDetailResponse.FromDto(dto.Order);
        return new(
            o.Id, o.OrderNo, o.Status, o.ShippingMode, o.Items, o.Subtotal, o.ShippingFee, o.Total, o.ShippingAddress, o.TrackingNo, o.CreatedAt,
            dto.WaitingForCustomOrder,
            new WorkshopOrderCustomerResponse(dto.Customer.Id, dto.Customer.FullName, dto.Customer.Email, dto.Customer.Phone));
    }
}

public sealed record ShippingSettingsResponse(decimal ShippingFee, decimal? FreeShippingThreshold, DateTimeOffset UpdatedAt)
{
    public static ShippingSettingsResponse FromDto(EsraAtolye.Application.Ordering.Shipping.ShippingSettingsDto dto) =>
        new(dto.ShippingFee, dto.FreeShippingThreshold, dto.UpdatedAt);
}

public sealed record UpdateShippingSettingsRequest(decimal ShippingFee, decimal? FreeShippingThreshold);

/// <summary>Sözleşmedeki WorkshopSummary (g7-11).</summary>
public sealed record WorkshopSummaryResponse(
    int PendingQuoteCount,
    int OrdersToPrepareCount,
    int LowStockProductCount,
    int LowStockFabricCount)
{
    public static WorkshopSummaryResponse FromDto(EsraAtolye.Application.Ordering.Workshop.WorkshopSummaryDto dto) =>
        new(dto.PendingQuoteCount, dto.OrdersToPrepareCount, dto.LowStockProductCount, dto.LowStockFabricCount);
}
