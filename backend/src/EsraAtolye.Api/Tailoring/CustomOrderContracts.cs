using EsraAtolye.Api.Measurement;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Api.Tailoring;

public sealed record CreateCustomOrderRequest(
    Guid TemplateId,
    Guid FabricId,
    IReadOnlyList<Guid>? OptionIds,
    IReadOnlyList<MeasurementValueRequest>? Measurements);

public sealed record DesignFabricResponse(Guid Id, string Name);

public sealed record SelectedOptionResponse(Guid Id, string Group, string Code, string Name)
{
    public static SelectedOptionResponse FromDto(SelectedOptionDto dto) =>
        new(dto.Id, OptionGroupContract.ToContract(dto.Group), dto.Code, dto.Name);
}

public sealed record CustomDesignResponse(
    Guid Id,
    GarmentTemplateResponse Template,
    DesignFabricResponse Fabric,
    IReadOnlyList<SelectedOptionResponse> SelectedOptions)
{
    public static CustomDesignResponse FromDto(CustomDesignDto dto) =>
        new(
            dto.Id,
            GarmentTemplateResponse.FromDto(dto.Template),
            new DesignFabricResponse(dto.Fabric.Id, dto.Fabric.Name),
            dto.SelectedOptions.Select(SelectedOptionResponse.FromDto).ToArray());
}

public sealed record CustomOrderShippingAddressResponse(
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine)
{
    /// <summary>Ödemeden önce adres yoktur; null döner.</summary>
    public static CustomOrderShippingAddressResponse? FromValueObject(ShippingAddress? address) =>
        address is null
            ? null
            : new(address.FullName, address.Phone, address.City, address.District, address.AddressLine);
}

public sealed record QuoteResponse(Guid Id, decimal Price, int DeliveryDays, string? Note, DateTimeOffset ValidUntil, DateTimeOffset CreatedAt)
{
    public static QuoteResponse FromDto(QuoteDto dto) =>
        new(dto.Id, dto.Price, dto.DeliveryDays, dto.Note, dto.ValidUntil, dto.CreatedAt);
}

public sealed record CustomOrderStatusChangeResponse(string? FromStatus, string ToStatus, DateTimeOffset ChangedAt)
{
    public static CustomOrderStatusChangeResponse FromDto(CustomOrderStatusChangeDto dto) =>
        new(dto.FromStatus?.ToString(), dto.ToStatus.ToString(), dto.ChangedAt);
}

public sealed record CustomOrderDetailResponse(
    Guid Id,
    string OrderNo,
    string Status,
    CustomDesignResponse Design,
    IReadOnlyList<MeasurementValueResponse> Measurements,
    CustomOrderShippingAddressResponse? ShippingAddress,
    string? TrackingNo,
    IReadOnlyList<QuoteResponse> Quotes,
    IReadOnlyList<CustomOrderStatusChangeResponse> StatusHistory,
    DateTimeOffset CreatedAt,
    CustomOrderPaidOrderResponse? PaidOrder)
{
    public static CustomOrderDetailResponse FromDto(CustomOrderDetailDto dto) =>
        new(
            dto.Id,
            dto.OrderNo,
            dto.Status.ToString(),
            CustomDesignResponse.FromDto(dto.Design),
            dto.Measurements.Select(m => new MeasurementValueResponse(m.Code, m.ValueCm)).ToArray(),
            CustomOrderShippingAddressResponse.FromValueObject(dto.ShippingAddress),
            dto.TrackingNo,
            dto.Quotes.Select(QuoteResponse.FromDto).ToArray(),
            dto.StatusHistory.Select(CustomOrderStatusChangeResponse.FromDto).ToArray(),
            dto.CreatedAt,
            dto.PaidOrder is null ? null : new CustomOrderPaidOrderResponse(dto.PaidOrder.Id, dto.PaidOrder.OrderNo));
}

/// <summary>Sözleşmedeki CustomOrderPaidOrder (g7-12).</summary>
public sealed record CustomOrderPaidOrderResponse(Guid Id, string OrderNo);

public sealed record CustomOrderSummaryResponse(
    Guid Id,
    string OrderNo,
    string Status,
    string TemplateName,
    string FabricName,
    decimal? LatestQuotePrice,
    DateTimeOffset CreatedAt)
{
    public static CustomOrderSummaryResponse FromDto(CustomOrderSummaryDto dto) =>
        new(dto.Id, dto.OrderNo, dto.Status.ToString(), dto.TemplateName, dto.FabricName, dto.LatestQuotePrice, dto.CreatedAt);
}

public sealed record CustomOrderPageResponse(
    IReadOnlyList<CustomOrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static CustomOrderPageResponse FromDto(PagedResult<CustomOrderSummaryDto> paged) =>
        new(paged.Items.Select(CustomOrderSummaryResponse.FromDto).ToArray(), paged.Page, paged.PageSize, paged.TotalCount);
}

public sealed record CreateQuoteRequest(decimal Price, int DeliveryDays, string? Note);

public sealed record UpdateCustomOrderStatusRequest(string? Status, string? TrackingNo);

public sealed record WorkshopCustomerResponse(Guid Id, string FullName, string Email, string? Phone)
{
    public static WorkshopCustomerResponse FromDto(WorkshopCustomerDto dto) => new(dto.Id, dto.FullName, dto.Email, dto.Phone);
}

/// <summary>WorkshopCustomOrderDetail: CustomOrderDetail alanları ve customer (sözleşmede allOf).</summary>
public sealed record WorkshopCustomOrderDetailResponse(
    Guid Id,
    string OrderNo,
    string Status,
    CustomDesignResponse Design,
    IReadOnlyList<MeasurementValueResponse> Measurements,
    CustomOrderShippingAddressResponse? ShippingAddress,
    string? TrackingNo,
    IReadOnlyList<QuoteResponse> Quotes,
    IReadOnlyList<CustomOrderStatusChangeResponse> StatusHistory,
    DateTimeOffset CreatedAt,
    CustomOrderPaidOrderResponse? PaidOrder,
    WorkshopCustomerResponse Customer)
{
    public static WorkshopCustomOrderDetailResponse FromDto(WorkshopCustomOrderDetailDto dto)
    {
        var o = CustomOrderDetailResponse.FromDto(dto.Order);
        return new(
            o.Id, o.OrderNo, o.Status, o.Design, o.Measurements, o.ShippingAddress, o.TrackingNo, o.Quotes, o.StatusHistory, o.CreatedAt,
            o.PaidOrder,
            WorkshopCustomerResponse.FromDto(dto.Customer));
    }
}

public sealed record WorkshopCustomOrderSummaryResponse(
    Guid Id,
    string OrderNo,
    string Status,
    string TemplateName,
    string FabricName,
    decimal? LatestQuotePrice,
    DateTimeOffset CreatedAt,
    string CustomerName,
    string? TrackingNo)
{
    public static WorkshopCustomOrderSummaryResponse FromDto(WorkshopCustomOrderSummaryDto dto) =>
        new(dto.Id, dto.OrderNo, dto.Status.ToString(), dto.TemplateName, dto.FabricName, dto.LatestQuotePrice, dto.CreatedAt, dto.CustomerName, dto.TrackingNo);
}

public sealed record WorkshopCustomOrderPageResponse(
    IReadOnlyList<WorkshopCustomOrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static WorkshopCustomOrderPageResponse FromDto(PagedResult<WorkshopCustomOrderSummaryDto> paged) =>
        new(paged.Items.Select(WorkshopCustomOrderSummaryResponse.FromDto).ToArray(), paged.Page, paged.PageSize, paged.TotalCount);
}
