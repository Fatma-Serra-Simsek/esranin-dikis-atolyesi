using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Ordering.Workshop;

/// <summary>Panel özet kartları (getWorkshopSummary; g7-11).</summary>
public sealed record WorkshopSummaryDto(
    int PendingQuoteCount,
    int OrdersToPrepareCount,
    int LowStockProductCount,
    int LowStockFabricCount);

public sealed record GetWorkshopSummaryQuery : IQuery<Result<WorkshopSummaryDto>>;

/// <summary>
/// Ordering kendi siparişlerini sayar; özel siparişleri Tailoring'in <see cref="ICustomOrderCounts"/>, düşük stoğu
/// Catalog'un <see cref="ICatalogStockSummary"/> arayüzüyle okur. Hazırlanacak siparişler: hazır ürün kısmı Paid ya da
/// Preparing olan siparişler ile Paid, Cutting ya da Sewing durumundaki özel siparişler (sözleşme).
/// </summary>
internal sealed class GetWorkshopSummaryQueryHandler(
    IOrderQueries orderQueries,
    ICustomOrderCounts customOrderCounts,
    ICatalogStockSummary catalogStockSummary) : IQueryHandler<GetWorkshopSummaryQuery, Result<WorkshopSummaryDto>>
{
    public async Task<Result<WorkshopSummaryDto>> Handle(GetWorkshopSummaryQuery query, CancellationToken cancellationToken)
    {
        var productOrders = await orderQueries.CountProductOrdersToPrepareAsync(cancellationToken);
        var customOrders = await customOrderCounts.GetWorkshopCountsAsync(cancellationToken);
        var stock = await catalogStockSummary.GetLowStockCountsAsync(cancellationToken);

        return Result.Success(new WorkshopSummaryDto(
            customOrders.AwaitingQuote,
            productOrders + customOrders.InProduction,
            stock.LowStockProducts,
            stock.LowStockFabrics));
    }
}
