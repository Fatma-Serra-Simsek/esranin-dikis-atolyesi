using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public sealed record GetFabricQuery(Guid Id) : IQuery<Result<FabricDetailDto>>;

internal sealed class GetFabricQueryHandler(IFabricQueries fabricQueries, ICatalogCache catalogCache)
    : IQueryHandler<GetFabricQuery, Result<FabricDetailDto>>
{
    public Task<Result<FabricDetailDto>> Handle(
        GetFabricQuery query,
        CancellationToken cancellationToken) =>
        catalogCache.GetOrCreateAsync(
            $"catalog:fabrics:detail:{query.Id:N}",
            CatalogCacheArea.Fabrics,
            async () =>
            {
                var fabric = await fabricQueries.GetFabricAsync(query.Id, cancellationToken);
                return fabric is null
                    ? Result.Failure<FabricDetailDto>(CatalogErrors.FabricNotFound)
                    : Result.Success(fabric);
            },
            cancellationToken);
}
