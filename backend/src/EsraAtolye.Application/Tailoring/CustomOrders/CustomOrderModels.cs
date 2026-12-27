using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Tailoring.Templates;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

public sealed record DesignFabricDto(Guid Id, string Name);

public sealed record SelectedOptionDto(Guid Id, OptionGroup Group, string Code, string Name);

public sealed record CustomDesignDto(
    Guid Id,
    GarmentTemplateDto Template,
    DesignFabricDto Fabric,
    IReadOnlyList<SelectedOptionDto> SelectedOptions);

public sealed record QuoteDto(Guid Id, decimal Price, int DeliveryDays, string? Note, DateTimeOffset ValidUntil, DateTimeOffset CreatedAt);

public sealed record CustomOrderStatusChangeDto(CustomOrderStatus? FromStatus, CustomOrderStatus ToStatus, DateTimeOffset ChangedAt);

public sealed record CustomOrderDetailDto(
    Guid Id,
    string OrderNo,
    CustomOrderStatus Status,
    CustomDesignDto Design,
    IReadOnlyList<MeasurementEntry> Measurements,
    ShippingAddress? ShippingAddress,
    string? TrackingNo,
    IReadOnlyList<QuoteDto> Quotes,
    IReadOnlyList<CustomOrderStatusChangeDto> StatusHistory,
    DateTimeOffset CreatedAt,
    PaidOrderRefDto? PaidOrder = null);

/// <summary>Özel siparişin ödendiği sipariş (g7-12; sözleşmedeki CustomOrderPaidOrder).</summary>
public sealed record PaidOrderRefDto(Guid Id, string OrderNo);

/// <summary>
/// Ödenen siparişi Ordering'in <see cref="EsraAtolye.Application.Ordering.Orders.IOrderReader"/> arayüzüyle bulur
/// (Tailoring Ordering'in tablolarına gitmez). Durum geçmişinde Paid yoksa (ödemeden önce ya da ödemeden iptal)
/// sorgu yapılmaz. Aynı özel sipariş ikinci bir sepetten de ödendiyse (o kalem iade edilir) özel siparişin Paid
/// olduğu ana en yakın ödeme zamanlı sipariş seçilir; ikisi aynı kayıtta yazıldığı için bu, asıl siparişin kendisidir.
/// </summary>
internal static class PaidOrderRef
{
    public static async Task<CustomOrderDetailDto> AttachAsync(
        CustomOrderDetailDto detail,
        EsraAtolye.Application.Ordering.Orders.IOrderReader orderReader,
        CancellationToken cancellationToken)
    {
        var paidAt = detail.StatusHistory.FirstOrDefault(h => h.ToStatus == CustomOrderStatus.Paid)?.ChangedAt;
        if (paidAt is null)
        {
            return detail;
        }

        var order = (await orderReader.ListPaidByCustomOrderIdAsync(detail.Id, cancellationToken))
            .Where(o => o.PaidAt.HasValue)
            .OrderBy(o => (o.PaidAt!.Value - paidAt.Value).Duration())
            .FirstOrDefault();
        return order is null ? detail : detail with { PaidOrder = new PaidOrderRefDto(order.Id, order.OrderNo) };
    }
}

public sealed record CustomOrderSummaryDto(
    Guid Id,
    string OrderNo,
    CustomOrderStatus Status,
    string TemplateName,
    string FabricName,
    decimal? LatestQuotePrice,
    DateTimeOffset CreatedAt);

/// <summary>Liste satırı; kumaş adı Catalog'dan IFabricLookup ile eklenir.</summary>
public sealed record CustomOrderListRow(
    Guid Id,
    string OrderNo,
    CustomOrderStatus Status,
    string TemplateName,
    Guid FabricId,
    decimal? LatestQuotePrice,
    DateTimeOffset CreatedAt);

/// <summary>Ayrıntı için Tailoring tablolarından okunan sipariş, tasarım ve şablon.</summary>
public sealed record CustomOrderDetailData(CustomOrder Order, CustomDesign Design, GarmentTemplate Template);

public interface ICustomOrderNumberGenerator
{
    /// <summary>OZ-YYYY-NNNNNN biçiminde sipariş numarası; sayı tailoring.custom_order_no_seq dizisinden gelir.</summary>
    Task<string> NextAsync(CancellationToken cancellationToken = default);
}

public interface IGarmentTemplateRepository
{
    Task<GarmentTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICustomDesignRepository
{
    void Add(CustomDesign design);
}

public interface ICustomOrderRepository
{
    void Add(CustomOrder order);

    /// <summary>Değiştirmek için izlenen sipariş (geçmiş ve tekliflerle); yoksa null.</summary>
    Task<CustomOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Panel listesi satırı (g7-01); müşteri adı Identity'den, kumaş adı Catalog'dan eklenir.</summary>
public sealed record WorkshopCustomOrderListRow(
    Guid Id,
    string OrderNo,
    Guid UserId,
    CustomOrderStatus Status,
    string TemplateName,
    Guid FabricId,
    decimal? LatestQuotePrice,
    string? TrackingNo,
    DateTimeOffset CreatedAt);

public interface ICustomOrderQueries
{
    Task<PagedResult<CustomOrderListRow>> ListForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CustomOrderDetailData?> GetDetailForUserAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Panel listesi (g7-01). Durum boşsa hepsi. Yalnızca AwaitingQuote istenirse en eski üstte, diğer durumda en yeni üstte.
    /// </summary>
    Task<PagedResult<WorkshopCustomOrderListRow>> ListForWorkshopAsync(
        IReadOnlyCollection<CustomOrderStatus> statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Panel ayrıntısı; kullanıcı filtresi yoktur.</summary>
    Task<CustomOrderDetailData?> GetDetailAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Sepet ve ödeme için özet bilgi (g7-02).</summary>
    Task<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>> GetCartInfoAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default);
}

internal static class CustomOrderMapper
{
    public static CustomOrderDetailDto ToDetail(CustomOrder order, CustomDesign design, GarmentTemplate template, string fabricName)
    {
        var selectedIds = design.Selections.Select(s => s.OptionId).ToHashSet();
        var selectedOptions = template.Options
            .Where(o => selectedIds.Contains(o.Id))
            .OrderBy(o => o.Group)
            .Select(o => new SelectedOptionDto(o.Id, o.Group, o.Code, o.Name))
            .ToArray();

        return new CustomOrderDetailDto(
            order.Id,
            order.OrderNo,
            order.Status,
            new CustomDesignDto(
                design.Id,
                new GarmentTemplateDto(template.Id, template.Code, template.Name),
                new DesignFabricDto(design.FabricId, fabricName),
                selectedOptions),
            order.Measurements,
            order.ShippingAddress,
            order.TrackingNo,
            order.Quotes
                .OrderBy(q => q.CreatedAt)
                .Select(q => new QuoteDto(q.Id, q.Price, q.DeliveryDays, q.Note, q.ValidUntil, q.CreatedAt))
                .ToArray(),
            order.StatusHistory
                .OrderBy(h => h.ChangedAt)
                .Select(h => new CustomOrderStatusChangeDto(h.FromStatus, h.ToStatus, h.ChangedAt))
                .ToArray(),
            order.CreatedAt);
    }
}
