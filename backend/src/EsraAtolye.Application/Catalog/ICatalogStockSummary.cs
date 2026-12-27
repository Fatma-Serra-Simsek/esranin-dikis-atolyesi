namespace EsraAtolye.Application.Catalog;

/// <summary>Panel özeti için düşük stok sayıları (g7-11).</summary>
/// <param name="LowStockProducts">Herhangi bir bedeninin stoğu eşikte ya da altında olan aktif ürünler.</param>
/// <param name="LowStockFabrics">Stoğu eşikte ya da altında (metre) olan aktif kumaşlar.</param>
public sealed record CatalogStockSummaryDto(int LowStockProducts, int LowStockFabrics);

/// <summary>
/// Catalog'un panel özetine verdiği düşük stok sayıları (g7-11). Eşikler Workshop:LowStock:SizeQuantity (varsayılan 1)
/// ve Workshop:LowStock:FabricMeters (varsayılan 3) ayarlarından okunur.
/// </summary>
public interface ICatalogStockSummary
{
    Task<CatalogStockSummaryDto> GetLowStockCountsAsync(CancellationToken cancellationToken = default);
}
