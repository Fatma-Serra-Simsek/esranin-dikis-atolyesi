using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Catalog;

public sealed class CatalogQueryCacheTests
{
    [Fact]
    public async Task Product_queries_use_products_cache_area_and_reload_after_invalidate()
    {
        var cache = new InMemoryStubCatalogCache();
        var queries = new StubProductQueries();

        var listCategories = new ListCategoriesQueryHandler(queries, cache);
        var listProducts = new ListProductsQueryHandler(queries, cache);
        var getProduct = new GetProductQueryHandler(queries, cache);

        var id = Guid.NewGuid();
        await listCategories.Handle(new ListCategoriesQuery(), CancellationToken.None);
        await listCategories.Handle(new ListCategoriesQuery(), CancellationToken.None);
        await listProducts.Handle(new ListProductsQuery(Category: "Elbiseler", Size: "m"), CancellationToken.None);
        await listProducts.Handle(new ListProductsQuery(Category: " elbiseler ", Size: "M"), CancellationToken.None);
        await getProduct.Handle(new GetProductQuery(id), CancellationToken.None);
        await getProduct.Handle(new GetProductQuery(id), CancellationToken.None);

        Assert.Equal(1, queries.ListCategoriesCalls);
        Assert.Equal(1, queries.ListProductsCalls);
        Assert.Equal(1, queries.GetProductCalls);

        cache.InvalidateProducts();

        await listCategories.Handle(new ListCategoriesQuery(), CancellationToken.None);
        await listProducts.Handle(new ListProductsQuery(Category: "elbiseler", Size: "M"), CancellationToken.None);
        await getProduct.Handle(new GetProductQuery(id), CancellationToken.None);

        Assert.Equal(2, queries.ListCategoriesCalls);
        Assert.Equal(2, queries.ListProductsCalls);
        Assert.Equal(2, queries.GetProductCalls);
    }

    [Fact]
    public async Task Fabric_queries_use_fabrics_cache_area_and_reload_after_invalidate()
    {
        var cache = new InMemoryStubCatalogCache();
        var queries = new StubFabricQueries();

        var listFabrics = new ListFabricsQueryHandler(queries, cache);
        var getFabric = new GetFabricQueryHandler(queries, cache);

        var id = Guid.NewGuid();
        await listFabrics.Handle(new ListFabricsQuery(Type: "ŞİFON", Color: "KIRMIZI"), CancellationToken.None);
        await listFabrics.Handle(new ListFabricsQuery(Type: "şifon", Color: "Kırmızı"), CancellationToken.None);
        await getFabric.Handle(new GetFabricQuery(id), CancellationToken.None);
        await getFabric.Handle(new GetFabricQuery(id), CancellationToken.None);

        Assert.Equal(1, queries.ListFabricsCalls);
        Assert.Equal(1, queries.GetFabricCalls);

        cache.InvalidateFabrics();

        await listFabrics.Handle(new ListFabricsQuery(Type: "şifon", Color: "kırmızı"), CancellationToken.None);
        await getFabric.Handle(new GetFabricQuery(id), CancellationToken.None);

        Assert.Equal(2, queries.ListFabricsCalls);
        Assert.Equal(2, queries.GetFabricCalls);
    }

    [Fact]
    public async Task Missing_product_or_fabric_is_not_cached()
    {
        var cache = new InMemoryStubCatalogCache();
        var productQueries = new StubProductQueries { ReturnNullDetail = true };
        var fabricQueries = new StubFabricQueries { ReturnNullDetail = true };

        var getProduct = new GetProductQueryHandler(productQueries, cache);
        var getFabric = new GetFabricQueryHandler(fabricQueries, cache);

        var id = Guid.NewGuid();
        var p1 = await getProduct.Handle(new GetProductQuery(id), CancellationToken.None);
        var p2 = await getProduct.Handle(new GetProductQuery(id), CancellationToken.None);
        var f1 = await getFabric.Handle(new GetFabricQuery(id), CancellationToken.None);
        var f2 = await getFabric.Handle(new GetFabricQuery(id), CancellationToken.None);

        Assert.Equal(CatalogErrors.ProductNotFound, p1.Error);
        Assert.Equal(CatalogErrors.ProductNotFound, p2.Error);
        Assert.Equal(2, productQueries.GetProductCalls);

        Assert.Equal(CatalogErrors.FabricNotFound, f1.Error);
        Assert.Equal(CatalogErrors.FabricNotFound, f2.Error);
        Assert.Equal(2, fabricQueries.GetFabricCalls);
    }

    private sealed class InMemoryStubCatalogCache : ICatalogCache
    {
        private readonly Dictionary<string, (CatalogCacheArea Area, object Value)> _store = new(StringComparer.Ordinal);

        public async Task<Result<T>> GetOrCreateAsync<T>(
            string key,
            CatalogCacheArea area,
            Func<Task<Result<T>>> factory,
            CancellationToken cancellationToken = default)
        {
            if (_store.TryGetValue(key, out var entry) && entry.Area == area)
            {
                return Result.Success((T)entry.Value);
            }

            var result = await factory();
            if (result.IsSuccess)
            {
                _store[key] = (area, result.Value!);
            }

            return result;
        }

        public void InvalidateProducts() => RemoveArea(CatalogCacheArea.Products);

        public void InvalidateFabrics() => RemoveArea(CatalogCacheArea.Fabrics);

        private void RemoveArea(CatalogCacheArea area)
        {
            foreach (var key in _store.Where(kv => kv.Value.Area == area).Select(kv => kv.Key).ToList())
            {
                _store.Remove(key);
            }
        }
    }

    private sealed class StubProductQueries : IProductQueries
    {
        public int ListCategoriesCalls { get; private set; }
        public int ListProductsCalls { get; private set; }
        public int GetProductCalls { get; private set; }
        public bool ReturnNullDetail { get; init; }

        public Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default)
        {
            ListCategoriesCalls++;
            return Task.FromResult<IReadOnlyList<CategoryDto>>([]);
        }

        public Task<PagedResult<ProductSummaryDto>> ListProductsAsync(
            ListProductsFilter filter,
            CancellationToken cancellationToken = default)
        {
            ListProductsCalls++;
            return Task.FromResult(new PagedResult<ProductSummaryDto>([], filter.Page, filter.PageSize, 0));
        }

        public Task<ProductDetailDto?> GetProductAsync(Guid id, CancellationToken cancellationToken = default)
        {
            GetProductCalls++;
            if (ReturnNullDetail)
            {
                return Task.FromResult<ProductDetailDto?>(null);
            }

            return Task.FromResult<ProductDetailDto?>(new ProductDetailDto(
                id, Guid.NewGuid(), "Elbise", "elbise", null, 100m, null, [], [], DateTimeOffset.UtcNow));
        }

        public Task<PagedResult<WorkshopProductDto>> ListWorkshopProductsAsync(
            ListWorkshopProductsFilter filter,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<WorkshopProductDto>([], filter.Page, filter.PageSize, 0));

        public Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> SlugExistsAsync(
            string slug,
            Guid? excludeProductId = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class StubFabricQueries : IFabricQueries
    {
        public int ListFabricsCalls { get; private set; }
        public int GetFabricCalls { get; private set; }
        public bool ReturnNullDetail { get; init; }

        public Task<PagedResult<FabricSummaryDto>> ListFabricsAsync(
            ListFabricsFilter filter,
            CancellationToken cancellationToken = default)
        {
            ListFabricsCalls++;
            return Task.FromResult(new PagedResult<FabricSummaryDto>([], filter.Page, filter.PageSize, 0));
        }

        public Task<FabricDetailDto?> GetFabricAsync(Guid id, CancellationToken cancellationToken = default)
        {
            GetFabricCalls++;
            if (ReturnNullDetail)
            {
                return Task.FromResult<FabricDetailDto?>(null);
            }

            return Task.FromResult<FabricDetailDto?>(new FabricDetailDto(
                id, "Keten", "Keten", "Bej", "%100 keten", "None", "Medium", 300m, null, 10m, []));
        }

        public Task<PagedResult<WorkshopFabricDto>> ListWorkshopFabricsAsync(
            ListWorkshopFabricsFilter filter,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<WorkshopFabricDto>([], filter.Page, filter.PageSize, 0));
    }
}
