using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using EsraAtolye.Infrastructure.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using EsraAtolye.IntegrationTests.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsraAtolye.IntegrationTests.Catalog.Workshop;

/// <summary>
/// Esra panelindeki ürün ve kumaş değişikliklerinin mağaza önbelleğini hemen temizlediğini,
/// başarısız kayıtlarda ise temizlemediğini doğrular.
/// </summary>
public sealed class WorkshopCatalogCacheInvalidationTests(AuthorizationFixture authFixture)
    : IClassFixture<AuthorizationFixture>
{
    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICatalogCache>();
                services.AddSingleton<CatalogCache>();
                services.AddSingleton<CountingCatalogCache>(sp =>
                    new CountingCatalogCache(sp.GetRequiredService<CatalogCache>()));
                services.AddSingleton<ICatalogCache>(sp => sp.GetRequiredService<CountingCatalogCache>());
            });
        });

    private HttpClient CreateWorkshopClient(WebApplicationFactory<Program> appFactory)
    {
        var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));
        return client;
    }

    [Fact]
    public async Task Workshop_product_changes_are_visible_in_store_list_and_detail_immediately()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var listUrl = $"/api/products?category={category.Slug.Value}";

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = CreateWorkshopClient(appFactory);

            // Boş liste önbelleğe girer.
            using (var list = await GetJsonAsync(client, listUrl))
            {
                Assert.Empty(list.RootElement.GetProperty("items").EnumerateArray());
            }

            // Panelden ürün oluşturulur; mağaza listesinde hemen görünür.
            Guid productId;
            using (var res = await client.PostAsJsonAsync(
                       "/api/workshop/products",
                       ProductPayload(category.Id, $"Eski Ad {suffix}", 100m)))
            {
                Assert.Equal(HttpStatusCode.Created, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                productId = doc.RootElement.GetProperty("id").GetGuid();
            }

            var detailUrl = $"/api/products/{productId}";
            await AssertProductAsync(client, listUrl, detailUrl, $"Eski Ad {suffix}", 100m);

            // Panelden ad ve fiyat değiştirilir; liste ve detay yeni hali hemen döndürür.
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/products/{productId}",
                       ProductPayload(category.Id, $"Yeni Ad {suffix}", 250m)))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            }

            await AssertProductAsync(client, listUrl, detailUrl, $"Yeni Ad {suffix}", 250m);

            // Pasif yapılan ürün listeden hemen kalkar, detayı 404 döner.
            using (var res = await client.PatchAsJsonAsync(
                       $"/api/workshop/products/{productId}/status",
                       new { isActive = false }))
            {
                Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            }

            using (var list = await GetJsonAsync(client, listUrl))
            {
                Assert.Empty(list.RootElement.GetProperty("items").EnumerateArray());
            }

            using (var detail = await client.GetAsync(detailUrl))
            {
                Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
            }

            // Yeniden aktif yapılan ürün önbelleğe rağmen mağaza listesine ve detaya hemen geri döner.
            using (var res = await client.PatchAsJsonAsync(
                       $"/api/workshop/products/{productId}/status",
                       new { isActive = true }))
            {
                Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            }

            await AssertProductAsync(client, listUrl, detailUrl, $"Yeni Ad {suffix}", 250m);
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Set<Product>().Where(p => p.CategoryId == category.Id).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Workshop_fabric_changes_are_visible_in_store_list_and_detail_immediately()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var type = $"Tur-{suffix}";
        var listUrl = $"/api/fabrics?type=tur-{suffix}";
        Guid? fabricId = null;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        try
        {
            using var client = CreateWorkshopClient(appFactory);

            // Boş liste önbelleğe girer.
            using (var list = await GetJsonAsync(client, listUrl))
            {
                Assert.Empty(list.RootElement.GetProperty("items").EnumerateArray());
            }

            // Panelden kumaş oluşturulur; mağaza listesinde hemen görünür.
            using (var res = await client.PostAsJsonAsync(
                       "/api/workshop/fabrics",
                       FabricPayload($"Eski Kumas {suffix}", type, 100m)))
            {
                Assert.Equal(HttpStatusCode.Created, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                fabricId = doc.RootElement.GetProperty("id").GetGuid();
            }

            var detailUrl = $"/api/fabrics/{fabricId}";
            await AssertFabricAsync(client, listUrl, detailUrl, $"Eski Kumas {suffix}", 100m);

            // Panelden ad ve metre fiyatı değiştirilir; liste ve detay yeni hali hemen döndürür.
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/fabrics/{fabricId}",
                       FabricPayload($"Yeni Kumas {suffix}", type, 250m)))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            }

            await AssertFabricAsync(client, listUrl, detailUrl, $"Yeni Kumas {suffix}", 250m);

            // Pasif yapılan kumaş listeden hemen kalkar, detayı 404 döner.
            using (var res = await client.PatchAsJsonAsync(
                       $"/api/workshop/fabrics/{fabricId}/status",
                       new { isActive = false }))
            {
                Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            }

            using (var list = await GetJsonAsync(client, listUrl))
            {
                Assert.Empty(list.RootElement.GetProperty("items").EnumerateArray());
            }

            using (var detail = await client.GetAsync(detailUrl))
            {
                Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
            }

            // Yeniden aktif yapılan kumaş önbelleğe rağmen mağaza listesine ve detaya hemen geri döner.
            using (var res = await client.PatchAsJsonAsync(
                       $"/api/workshop/fabrics/{fabricId}/status",
                       new { isActive = true }))
            {
                Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            }

            await AssertFabricAsync(client, listUrl, detailUrl, $"Yeni Kumas {suffix}", 250m);
        }
        finally
        {
            if (fabricId is { } id)
            {
                await using var scope = appFactory.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Set<Fabric>().Where(f => f.Id == id).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task Failed_workshop_product_saves_do_not_invalidate_cache_but_successful_save_does()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var product = Product.Create(
            category.Id, $"Urun A {suffix}", $"urun-a-{suffix}", null, 100m, null, DateTimeOffset.UtcNow, true).Value;
        var otherProduct = Product.Create(
            category.Id, $"Urun B {suffix}", $"urun-b-{suffix}", null, 100m, null, DateTimeOffset.UtcNow, true).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            db.Set<Product>().AddRange(product, otherProduct);
            await db.SaveChangesAsync();
        }

        var counter = appFactory.Services.GetRequiredService<CountingCatalogCache>();
        counter.Reset();

        try
        {
            using var client = CreateWorkshopClient(appFactory);

            // 400: geçersiz alan (negatif fiyat)
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/products/{product.Id}",
                       ProductPayload(category.Id, $"Urun A {suffix}", -1m)))
            {
                Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            }

            // 404: olmayan ürün
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/products/{Guid.NewGuid()}",
                       ProductPayload(category.Id, $"Urun A {suffix}", 150m)))
            {
                Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
            }

            // 409: başka ürünün kullandığı kısa ad
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/products/{product.Id}",
                       ProductPayload(category.Id, $"Urun A {suffix}", 150m, slug: otherProduct.Slug.Value)))
            {
                Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            }

            Assert.Equal(0, counter.ProductInvalidations);
            Assert.Equal(0, counter.FabricInvalidations);

            // Başarılı güncelleme önbelleği bir kez temizler.
            using (var res = await client.PutAsJsonAsync(
                       $"/api/workshop/products/{product.Id}",
                       ProductPayload(category.Id, $"Urun A {suffix}", 150m)))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            }

            Assert.Equal(1, counter.ProductInvalidations);
            Assert.Equal(0, counter.FabricInvalidations);
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Set<Product>().Where(p => p.CategoryId == category.Id).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Failed_workshop_fabric_save_does_not_invalidate_cache()
    {
        using var appFactory = CreateFactory();

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        var counter = appFactory.Services.GetRequiredService<CountingCatalogCache>();
        counter.Reset();

        using var client = CreateWorkshopClient(appFactory);

        // 404: olmayan kumaş
        using (var res = await client.PatchAsJsonAsync(
                   $"/api/workshop/fabrics/{Guid.NewGuid()}/status",
                   new { isActive = false }))
        {
            Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        }

        Assert.Equal(0, counter.FabricInvalidations);
        Assert.Equal(0, counter.ProductInvalidations);
    }

    private static object ProductPayload(Guid categoryId, string name, decimal price, string? slug = null) => new
    {
        categoryId,
        name,
        slug,
        description = (string?)null,
        price,
        garmentTemplateId = (Guid?)null,
        variants = new[] { new { size = "M", stockQuantity = 3 } },
        imageUrls = Array.Empty<string>()
    };

    private static object FabricPayload(string name, string type, decimal pricePerMeter) => new
    {
        name,
        type,
        color = "Bej",
        composition = "%100 pamuk",
        stretchLevel = "None",
        thicknessLevel = "Thin",
        careInstructions = (string?)null,
        pricePerMeter,
        stockMeters = 10m,
        imageUrls = Array.Empty<string>()
    };

    private static async Task AssertProductAsync(
        HttpClient client, string listUrl, string detailUrl, string expectedName, decimal expectedPrice)
    {
        using (var list = await GetJsonAsync(client, listUrl))
        {
            var item = Assert.Single(list.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(expectedName, item.GetProperty("name").GetString());
            Assert.Equal(expectedPrice, item.GetProperty("price").GetDecimal());
        }

        using var detail = await GetJsonAsync(client, detailUrl);
        Assert.Equal(expectedName, detail.RootElement.GetProperty("name").GetString());
        Assert.Equal(expectedPrice, detail.RootElement.GetProperty("price").GetDecimal());
    }

    private static async Task AssertFabricAsync(
        HttpClient client, string listUrl, string detailUrl, string expectedName, decimal expectedPrice)
    {
        using (var list = await GetJsonAsync(client, listUrl))
        {
            var item = Assert.Single(list.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(expectedName, item.GetProperty("name").GetString());
            Assert.Equal(expectedPrice, item.GetProperty("pricePerMeter").GetDecimal());
        }

        using var detail = await GetJsonAsync(client, detailUrl);
        Assert.Equal(expectedName, detail.RootElement.GetProperty("name").GetString());
        Assert.Equal(expectedPrice, detail.RootElement.GetProperty("pricePerMeter").GetDecimal());
    }

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>Gerçek önbelleği saran ve temizleme çağrılarını sayan test sarmalayıcısı.</summary>
    private sealed class CountingCatalogCache(ICatalogCache inner) : ICatalogCache
    {
        private int _productInvalidations;
        private int _fabricInvalidations;

        public int ProductInvalidations => Volatile.Read(ref _productInvalidations);

        public int FabricInvalidations => Volatile.Read(ref _fabricInvalidations);

        public void Reset()
        {
            Interlocked.Exchange(ref _productInvalidations, 0);
            Interlocked.Exchange(ref _fabricInvalidations, 0);
        }

        public Task<Result<T>> GetOrCreateAsync<T>(
            string key,
            CatalogCacheArea area,
            Func<Task<Result<T>>> factory,
            CancellationToken cancellationToken = default) =>
            inner.GetOrCreateAsync(key, area, factory, cancellationToken);

        public void InvalidateProducts()
        {
            Interlocked.Increment(ref _productInvalidations);
            inner.InvalidateProducts();
        }

        public void InvalidateFabrics()
        {
            Interlocked.Increment(ref _fabricInvalidations);
            inner.InvalidateFabrics();
        }
    }
}
