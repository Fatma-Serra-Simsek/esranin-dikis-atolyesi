using System.Globalization;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

internal sealed class ProductQueries(AppDbContext dbContext) : IProductQueries
{
    private static readonly Dictionary<string, int> StandardSizeOrder = new(StringComparer.OrdinalIgnoreCase)
    {
        ["XS"] = 0,
        ["S"] = 1,
        ["M"] = 2,
        ["L"] = 3,
        ["XL"] = 4,
        ["XXL"] = 5
    };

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

        var sortedVariants = SortVariants(raw.Variants);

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

    private static List<ProductVariantDto> SortVariants(List<ProductVariantDto> variants)
    {
        variants.Sort(static (left, right) =>
        {
            var leftKey = GetSizeSortKey(left.Size);
            var rightKey = GetSizeSortKey(right.Size);

            var groupCompare = leftKey.Group.CompareTo(rightKey.Group);
            if (groupCompare != 0)
            {
                return groupCompare;
            }

            var orderCompare = leftKey.Order.CompareTo(rightKey.Order);
            if (orderCompare != 0)
            {
                return orderCompare;
            }

            return StringComparer.OrdinalIgnoreCase.Compare(left.Size, right.Size);
        });

        return variants;
    }

    private static (int Group, int Order) GetSizeSortKey(string size)
    {
        if (StandardSizeOrder.TryGetValue(size, out var standardIndex))
        {
            return (0, standardIndex);
        }

        if (int.TryParse(size, NumberStyles.None, CultureInfo.InvariantCulture, out var numericSize))
        {
            return (1, numericSize);
        }

        return (2, 0);
    }
}
