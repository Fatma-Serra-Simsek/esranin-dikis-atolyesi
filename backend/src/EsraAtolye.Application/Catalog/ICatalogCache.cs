using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public enum CatalogCacheArea
{
    Products,
    Fabrics
}

public interface ICatalogCache
{
    Task<Result<T>> GetOrCreateAsync<T>(
        string key,
        CatalogCacheArea area,
        Func<Task<Result<T>>> factory,
        CancellationToken cancellationToken = default);

    void InvalidateProducts();

    void InvalidateFabrics();
}
