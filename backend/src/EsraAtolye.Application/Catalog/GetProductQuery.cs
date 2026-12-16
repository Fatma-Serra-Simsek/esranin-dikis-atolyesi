using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public sealed record GetProductQuery(Guid Id) : IQuery<Result<ProductDetailDto>>;

internal sealed class GetProductQueryHandler(IProductQueries productQueries)
    : IQueryHandler<GetProductQuery, Result<ProductDetailDto>>
{
    public async Task<Result<ProductDetailDto>> Handle(
        GetProductQuery query,
        CancellationToken cancellationToken)
    {
        var product = await productQueries.GetProductAsync(query.Id, cancellationToken);
        return product is null
            ? Result.Failure<ProductDetailDto>(CatalogErrors.ProductNotFound)
            : Result.Success(product);
    }
}
