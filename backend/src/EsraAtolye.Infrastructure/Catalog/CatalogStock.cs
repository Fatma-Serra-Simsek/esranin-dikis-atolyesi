using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

internal sealed class CatalogStock(AppDbContext dbContext, ICatalogCache catalogCache) : ICatalogStock
{
    public async Task<bool> TryDecreaseAsync(
        IReadOnlyCollection<StockDecreaseItem> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            return true;
        }

        var requiredByVariant = items
            .GroupBy(i => i.ProductVariantId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var variantIds = requiredByVariant.Keys.ToArray();

        var variants = await dbContext.Set<ProductVariant>()
            .Where(v => variantIds.Contains(v.Id))
            .ToListAsync(cancellationToken);

        if (variants.Count != variantIds.Length)
        {
            return false;
        }

        var byId = variants.ToDictionary(v => v.Id);

        foreach (var (variantId, quantity) in requiredByVariant)
        {
            if (byId[variantId].StockQuantity < quantity)
            {
                return false;
            }
        }

        foreach (var (variantId, quantity) in requiredByVariant)
        {
            var result = byId[variantId].DecreaseStock(quantity);
            if (result.IsFailure)
            {
                return false;
            }
        }

        catalogCache.InvalidateProducts();
        return true;
    }

    public async Task IncreaseAsync(
        IReadOnlyCollection<StockDecreaseItem> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            return;
        }

        var quantities = items
            .GroupBy(i => i.ProductVariantId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var variantIds = quantities.Keys.ToArray();

        var variants = await dbContext.Set<ProductVariant>()
            .Where(v => variantIds.Contains(v.Id))
            .ToListAsync(cancellationToken);

        foreach (var variant in variants)
        {
            variant.IncreaseStock(quantities[variant.Id]);
        }

        catalogCache.InvalidateProducts();
    }
}
