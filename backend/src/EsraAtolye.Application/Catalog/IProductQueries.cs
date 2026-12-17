using EsraAtolye.Application.Common.Paging;

namespace EsraAtolye.Application.Catalog;

public sealed record ListProductsFilter(
    string? Category,
    string? Size,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Sort,
    int Page,
    int PageSize);

public sealed record ListWorkshopProductsFilter(
    string? Search,
    bool? IsActive,
    int Page,
    int PageSize);

public interface IProductQueries
{
    Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<ProductSummaryDto>> ListProductsAsync(
        ListProductsFilter filter,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> GetProductAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<WorkshopProductDto>> ListWorkshopProductsAsync(
        ListWorkshopProductsFilter filter,
        CancellationToken cancellationToken = default);

    Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default);
}
