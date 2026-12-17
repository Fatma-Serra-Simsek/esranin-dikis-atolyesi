using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace EsraAtolye.Infrastructure.Catalog;

public sealed class CatalogCache(IMemoryCache memoryCache, ILogger<CatalogCache> logger) : ICatalogCache, IDisposable
{
    private static readonly TimeSpan EntryTtl = TimeSpan.FromMinutes(5);

    private readonly object _lock = new();
    private CancellationTokenSource _productsTokenSource = new();
    private CancellationTokenSource _fabricsTokenSource = new();

    public async Task<Result<T>> GetOrCreateAsync<T>(
        string key,
        CatalogCacheArea area,
        Func<Task<Result<T>>> factory,
        CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue(key, out T? cached) && cached is not null)
        {
            logger.LogDebug("Katalog önbelleği isabet: {Anahtar}", key);
            return Result.Success(cached);
        }

        logger.LogDebug("Katalog önbelleği ıskalama: {Anahtar}", key);

        // Üretici çağrısından önce belirteç yakalanır; arada Invalidate gelirse bayat veri önbelleğe yerleşmez.
        var changeToken = GetChangeToken(area);
        var result = await factory();

        if (result.IsSuccess && !changeToken.HasChanged)
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = EntryTtl
            };
            options.AddExpirationToken(changeToken);
            memoryCache.Set(key, result.Value, options);
        }

        return result;
    }

    public void InvalidateProducts()
    {
        ResetTokenSource(ref _productsTokenSource);
        logger.LogInformation("Katalog önbelleği temizlendi: {Alan}", CatalogCacheArea.Products);
    }

    public void InvalidateFabrics()
    {
        ResetTokenSource(ref _fabricsTokenSource);
        logger.LogInformation("Katalog önbelleği temizlendi: {Alan}", CatalogCacheArea.Fabrics);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _productsTokenSource.Dispose();
            _fabricsTokenSource.Dispose();
        }
    }

    private CancellationChangeToken GetChangeToken(CatalogCacheArea area)
    {
        lock (_lock)
        {
            var source = area == CatalogCacheArea.Products ? _productsTokenSource : _fabricsTokenSource;
            return new CancellationChangeToken(source.Token);
        }
    }

    private void ResetTokenSource(ref CancellationTokenSource source)
    {
        CancellationTokenSource previous;
        lock (_lock)
        {
            previous = source;
            source = new CancellationTokenSource();
        }

        previous.Cancel();
        previous.Dispose();
    }
}
