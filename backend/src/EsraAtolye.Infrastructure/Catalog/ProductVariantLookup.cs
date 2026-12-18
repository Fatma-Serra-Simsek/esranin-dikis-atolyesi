using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

internal sealed class ProductVariantLookup(AppDbContext dbContext) : IProductVariantLookup
{
    public async Task<IReadOnlyDictionary<Guid, ProductVariantSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken = default)
    {
        if (variantIds.Count == 0)
        {
            return new Dictionary<Guid, ProductVariantSnapshot>();
        }

        var distinctIds = variantIds.Distinct().ToArray();

        var rows = await (
            from variant in dbContext.Set<ProductVariant>().AsNoTracking()
            join product in dbContext.Set<Product>().AsNoTracking() on variant.ProductId equals product.Id
            join category in dbContext.Set<Category>().AsNoTracking() on product.CategoryId equals category.Id
            where distinctIds.Contains(variant.Id)
            select new
            {
                variant.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                variant.Size,
                UnitPrice = product.Price,
                ImageUrl = dbContext.Set<ProductImage>()
                    .AsNoTracking()
                    .Where(i => i.ProductId == product.Id)
                    .OrderBy(i => i.SortOrder)
                    .Select(i => i.Url)
                    .FirstOrDefault(),
                variant.StockQuantity,
                IsAvailable = product.IsActive && category.IsActive
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            r => r.Id,
            r => new ProductVariantSnapshot(
                r.Id,
                r.ProductId,
                r.ProductName,
                r.Size,
                r.UnitPrice,
                r.ImageUrl,
                r.StockQuantity,
                r.IsAvailable));
    }
}
