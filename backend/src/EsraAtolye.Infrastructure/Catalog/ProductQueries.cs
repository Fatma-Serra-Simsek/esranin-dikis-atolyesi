using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

internal sealed class ProductQueries(AppDbContext dbContext) : IProductQueries
{
    public async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<Category>()
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug.Value, c.SortOrder, c.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<ProductSummaryDto>> ListProductsAsync(
        ListProductsFilter filter,
        CancellationToken cancellationToken = default)
    {
        var activeCategories = dbContext.Set<Category>()
            .AsNoTracking()
            .Where(c => c.IsActive);

        IQueryable<Product> query = dbContext.Set<Product>()
            .AsNoTracking()
            .Where(p => p.IsActive && activeCategories.Any(c => c.Id == p.CategoryId));

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var slugResult = Slug.Create(filter.Category.Trim().ToLowerInvariant());
            if (slugResult.IsFailure)
            {
                return new PagedResult<ProductSummaryDto>([], filter.Page, filter.PageSize, 0);
            }

            var categorySlug = slugResult.Value;
            query = query.Where(p => activeCategories.Any(c => c.Id == p.CategoryId && c.Slug == categorySlug));
        }

        if (!string.IsNullOrWhiteSpace(filter.Size))
        {
            var normalizedSize = filter.Size.Trim().ToUpperInvariant();
            query = query.Where(p => p.Variants.Any(v => v.Size == normalizedSize && v.StockQuantity > 0));
        }

        if (filter.MinPrice.HasValue)
        {
            var minPrice = filter.MinPrice.Value;
            query = query.Where(p => p.Price >= minPrice);
        }

        if (filter.MaxPrice.HasValue)
        {
            var maxPrice = filter.MaxPrice.Value;
            query = query.Where(p => p.Price <= maxPrice);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        IOrderedQueryable<Product> ordered = filter.Sort switch
        {
            ProductSortOptions.PriceAsc => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSortOptions.PriceDesc => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSortOptions.NameAsc => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
        };

        var items = await ordered
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(p => new ProductSummaryDto(
                p.Id,
                p.CategoryId,
                p.Name,
                p.Slug.Value,
                p.Price,
                p.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Url)
                    .FirstOrDefault(),
                p.Variants.Any(v => v.StockQuantity > 0)))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductSummaryDto>(items, filter.Page, filter.PageSize, totalCount);
    }

    public async Task<ProductDetailDto?> GetProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var activeCategories = dbContext.Set<Category>()
            .AsNoTracking()
            .Where(c => c.IsActive);

        var raw = await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(p => p.Id == id && p.IsActive && activeCategories.Any(c => c.Id == p.CategoryId))
            .Select(p => new
            {
                p.Id,
                p.CategoryId,
                p.Name,
                Slug = p.Slug.Value,
                p.Description,
                p.Price,
                p.GarmentTemplateId,
                p.CreatedAt,
                Variants = p.Variants
                    .Select(v => new ProductVariantDto(v.Id, v.Size, v.StockQuantity))
                    .ToList(),
                Images = p.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new ProductImageDto(i.Id, i.Url, i.SortOrder))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (raw is null)
        {
            return null;
        }

        var sortedVariants = ProductVariantOrdering.Sort(raw.Variants);

        return new ProductDetailDto(
            raw.Id,
            raw.CategoryId,
            raw.Name,
            raw.Slug,
            raw.Description,
            raw.Price,
            raw.GarmentTemplateId,
            sortedVariants,
            raw.Images,
            raw.CreatedAt);
    }

    public async Task<PagedResult<WorkshopProductDto>> ListWorkshopProductsAsync(
        ListWorkshopProductsFilter filter,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Set<Product>().AsNoTracking();

        if (filter.IsActive.HasValue)
        {
            var isActive = filter.IsActive.Value;
            query = query.Where(p => p.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var trimmed = filter.Search.Trim();
            var normalizedTurkish = EscapeLike(trimmed.Replace('ı', 'i').Replace('İ', 'i'));
            var namePattern = $"%{normalizedTurkish}%";
            var slugPattern = $"%{EscapeLike(trimmed.ToLowerInvariant())}%";

            query = query.Where(p =>
                EF.Functions.ILike(p.Name.Replace("ı", "i").Replace("İ", "i"), namePattern, "\\")
                || EF.Functions.ILike((string)(object)p.Slug, slugPattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rawItems = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(p => new
            {
                p.Id,
                p.CategoryId,
                p.Name,
                Slug = p.Slug.Value,
                p.Description,
                p.Price,
                p.GarmentTemplateId,
                p.CreatedAt,
                p.IsActive,
                Variants = p.Variants
                    .Select(v => new ProductVariantDto(v.Id, v.Size, v.StockQuantity))
                    .ToList(),
                Images = p.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new ProductImageDto(i.Id, i.Url, i.SortOrder))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var items = rawItems
            .Select(raw => new WorkshopProductDto(
                raw.Id,
                raw.CategoryId,
                raw.Name,
                raw.Slug,
                raw.Description,
                raw.Price,
                raw.GarmentTemplateId,
                ProductVariantOrdering.Sort(raw.Variants),
                raw.Images,
                raw.CreatedAt,
                raw.IsActive))
            .ToList();

        return new PagedResult<WorkshopProductDto>(items, filter.Page, filter.PageSize, totalCount);
    }

    public Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        dbContext.Set<Category>()
            .AsNoTracking()
            .AnyAsync(c => c.Id == categoryId, cancellationToken);

    public Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var slugResult = Slug.Create(slug);
        if (slugResult.IsFailure)
        {
            return Task.FromResult(false);
        }

        var value = slugResult.Value;
        var query = dbContext.Set<Product>().AsNoTracking().Where(p => p.Slug == value);
        if (excludeProductId.HasValue)
        {
            var excludeId = excludeProductId.Value;
            query = query.Where(p => p.Id != excludeId);
        }

        return query.AnyAsync(cancellationToken);
    }

    private static string EscapeLike(string input) =>
        input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
