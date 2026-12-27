using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Catalog;

/// <summary>Düşük stok eşikleri (g7-11; G7 ortak kararları, 17 Aralık).</summary>
public sealed class LowStockOptions
{
    public const string SectionName = "Workshop:LowStock";

    /// <summary>Bir bedenin stoğu bu sayı ya da daha azsa ürün düşük stokludur.</summary>
    public int SizeQuantity { get; set; } = 1;

    /// <summary>Kumaşın stoğu bu metre ya da daha azsa kumaş düşük stokludur.</summary>
    public decimal FabricMeters { get; set; } = 3m;
}

internal sealed class CatalogStockSummary(AppDbContext dbContext, IOptions<LowStockOptions> options) : ICatalogStockSummary
{
    public async Task<CatalogStockSummaryDto> GetLowStockCountsAsync(CancellationToken cancellationToken = default)
    {
        var sizeQuantity = options.Value.SizeQuantity;
        var fabricMeters = options.Value.FabricMeters;

        var lowStockProducts = await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(p => p.IsActive && p.Variants.Any(v => v.StockQuantity <= sizeQuantity))
            .CountAsync(cancellationToken);

        var lowStockFabrics = await dbContext.Set<Fabric>()
            .AsNoTracking()
            .Where(f => f.IsActive && f.StockMeters <= fabricMeters)
            .CountAsync(cancellationToken);

        return new CatalogStockSummaryDto(lowStockProducts, lowStockFabrics);
    }
}
