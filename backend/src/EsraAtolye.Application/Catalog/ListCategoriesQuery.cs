using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public sealed record ListCategoriesQuery : IQuery<Result<IReadOnlyList<CategoryDto>>>;

internal sealed class ListCategoriesQueryHandler(IProductQueries productQueries, ICatalogCache catalogCache)
    : IQueryHandler<ListCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
    public Task<Result<IReadOnlyList<CategoryDto>>> Handle(
        ListCategoriesQuery query,
        CancellationToken cancellationToken) =>
        catalogCache.GetOrCreateAsync(
            "catalog:categories:list",
            CatalogCacheArea.Products,
            async () => Result.Success(await productQueries.ListCategoriesAsync(cancellationToken)),
            cancellationToken);
}
