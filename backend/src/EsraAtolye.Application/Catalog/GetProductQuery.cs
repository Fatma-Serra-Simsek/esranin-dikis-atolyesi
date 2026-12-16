using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public sealed record GetProductQuery(Guid Id) : IQuery<Result<ProductDetailDto>>;

internal sealed class GetProductQueryHandler(IProductQueries productQueries, ICatalogCache catalogCache)
    : IQueryHandler<GetProductQuery, Result<ProductDetailDto>>
{
    public Task<Result<ProductDetailDto>> Handle(
        GetProductQuery query,
        CancellationToken cancellationToken) =>
        catalogCache.GetOrCreateAsync(
            $"catalog:products:detail:{query.Id:N}",
            CatalogCacheArea.Products,
            async () =>
            {
                var product = await productQueries.GetProductAsync(query.Id, cancellationToken);
                return product is null
                    ? Result.Failure<ProductDetailDto>(CatalogErrors.ProductNotFound)
                    : Result.Success(product);
            },
            cancellationToken);
}
