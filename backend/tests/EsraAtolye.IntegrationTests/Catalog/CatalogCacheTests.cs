using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using EsraAtolye.Infrastructure.Catalog;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EsraAtolye.IntegrationTests.Catalog;

public sealed class CatalogCacheTests
{
    [Fact]
    public async Task Second_call_returns_cached_value_without_calling_factory_and_logs_debug_hit()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var logger = new ListLogger<CatalogCache>();
        using var cache = new CatalogCache(memoryCache, logger);

        var calls = 0;
        var first = await cache.GetOrCreateAsync("products:k1", CatalogCacheArea.Products, () =>
        {
            calls++;
            return Task.FromResult(Result.Success("ilk"));
        });

        var second = await cache.GetOrCreateAsync("products:k1", CatalogCacheArea.Products, () =>
        {
            calls++;
            return Task.FromResult(Result.Success("ikinci"));
        });

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal("ilk", second.Value);
        Assert.Equal(1, calls);
        Assert.Contains(logger.Entries, e => e.Level == LogLevel.Debug && e.Message.Contains("ıskalama", StringComparison.Ordinal));
        Assert.Contains(logger.Entries, e => e.Level == LogLevel.Debug && e.Message.Contains("isabet", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Failed_result_is_not_cached()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        using var cache = new CatalogCache(memoryCache, new ListLogger<CatalogCache>());

        var calls = 0;
        var first = await cache.GetOrCreateAsync("products:404", CatalogCacheArea.Products, () =>
        {
            calls++;
            return Task.FromResult(Result.Failure<string>(CatalogErrors.ProductNotFound));
        });

        var second = await cache.GetOrCreateAsync("products:404", CatalogCacheArea.Products, () =>
        {
            calls++;
            return Task.FromResult(Result.Success("bulundu"));
        });

        Assert.True(first.IsFailure);
        Assert.True(second.IsSuccess);
        Assert.Equal("bulundu", second.Value);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task InvalidateProducts_evicts_only_products_area_and_calls_factory_again()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        using var cache = new CatalogCache(memoryCache, new ListLogger<CatalogCache>());

        var productCalls = 0;
        var fabricCalls = 0;

        await cache.GetOrCreateAsync("p:1", CatalogCacheArea.Products, () =>
            Task.FromResult(Result.Success($"p-{++productCalls}")));
        await cache.GetOrCreateAsync("f:1", CatalogCacheArea.Fabrics, () =>
            Task.FromResult(Result.Success($"f-{++fabricCalls}")));

        cache.InvalidateProducts();

        var productAfter = await cache.GetOrCreateAsync("p:1", CatalogCacheArea.Products, () =>
            Task.FromResult(Result.Success($"p-{++productCalls}")));
        var fabricAfter = await cache.GetOrCreateAsync("f:1", CatalogCacheArea.Fabrics, () =>
            Task.FromResult(Result.Success($"f-{++fabricCalls}")));

        Assert.Equal("p-2", productAfter.Value);
        Assert.Equal(2, productCalls);
        Assert.Equal("f-1", fabricAfter.Value);
        Assert.Equal(1, fabricCalls);
    }

    [Fact]
    public async Task InvalidateFabrics_evicts_only_fabrics_area_and_calls_factory_again()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        using var cache = new CatalogCache(memoryCache, new ListLogger<CatalogCache>());

        var productCalls = 0;
        var fabricCalls = 0;

        await cache.GetOrCreateAsync("p:1", CatalogCacheArea.Products, () =>
            Task.FromResult(Result.Success($"p-{++productCalls}")));
        await cache.GetOrCreateAsync("f:1", CatalogCacheArea.Fabrics, () =>
            Task.FromResult(Result.Success($"f-{++fabricCalls}")));

        cache.InvalidateFabrics();

        var productAfter = await cache.GetOrCreateAsync("p:1", CatalogCacheArea.Products, () =>
            Task.FromResult(Result.Success($"p-{++productCalls}")));
        var fabricAfter = await cache.GetOrCreateAsync("f:1", CatalogCacheArea.Fabrics, () =>
            Task.FromResult(Result.Success($"f-{++fabricCalls}")));

        Assert.Equal("p-1", productAfter.Value);
        Assert.Equal(1, productCalls);
        Assert.Equal("f-2", fabricAfter.Value);
        Assert.Equal(2, fabricCalls);
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }
}
