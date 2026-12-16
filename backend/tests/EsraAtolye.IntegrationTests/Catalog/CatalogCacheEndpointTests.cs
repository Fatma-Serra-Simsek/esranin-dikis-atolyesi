using System.Net;
using System.Text.Json;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Catalog;

/// <summary>Veri değiştiğinde uçların Invalidate çağrılana kadar önbellekten, sonrasında veritabanından yanıt verdiğini doğrular.</summary>
public sealed class CatalogCacheEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private WebApplicationFactory<Program> CreateFactory() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
        });

    [Fact]
    public async Task Product_and_category_endpoints_return_new_data_after_InvalidateProducts()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"Eski-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var product = Product.Create(
            category.Id, $"Urun-{suffix}", $"urun-{suffix}", null, 100m, null, DateTimeOffset.UtcNow, true).Value;
        var listUrl = $"/api/products?category={category.Slug.Value}";
        var detailUrl = $"/api/products/{product.Id}";

        await using var scope = appFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cache = scope.ServiceProvider.GetRequiredService<ICatalogCache>();
        await db.Database.MigrateAsync();
        db.Set<Category>().Add(category);
        db.Set<Product>().Add(product);
        await db.SaveChangesAsync();
        cache.InvalidateProducts();

        try
        {
            using var client = appFactory.CreateClient();

            await AssertCatalogAsync(client, 100m, $"Eski-{suffix}");

            await db.Set<Product>().Where(p => p.Id == product.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, 250m));
            await db.Set<Category>().Where(c => c.Id == category.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Name, $"Yeni-{suffix}"));

            // Invalidate çağrılmadan uçlar önbellekteki eski veriyi döndürür.
            await AssertCatalogAsync(client, 100m, $"Eski-{suffix}");

            cache.InvalidateProducts();

            await AssertCatalogAsync(client, 250m, $"Yeni-{suffix}");
        }
        finally
        {
            await db.Set<Product>().Where(p => p.Id == product.Id).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
            cache.InvalidateProducts();
        }

        async Task AssertCatalogAsync(HttpClient client, decimal expectedPrice, string expectedCategoryName)
        {
            using var list = await GetJsonAsync(client, listUrl);
            var item = Assert.Single(list.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(expectedPrice, item.GetProperty("price").GetDecimal());

            using var detail = await GetJsonAsync(client, detailUrl);
            Assert.Equal(expectedPrice, detail.RootElement.GetProperty("price").GetDecimal());

            using var categories = await GetJsonAsync(client, "/api/categories");
            var ours = Assert.Single(
                categories.RootElement.EnumerateArray(),
                c => c.GetProperty("id").GetGuid() == category.Id);
            Assert.Equal(expectedCategoryName, ours.GetProperty("name").GetString());
        }
    }

    [Fact]
    public async Task Fabric_endpoints_return_new_data_after_InvalidateFabrics()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var fabric = Fabric.Create(
            $"Kumas-{suffix}", $"Tur-{suffix}", "Bej", "%100 pamuk",
            StretchLevel.None, ThicknessLevel.Thin, null, 100m, 5m, isActive: true).Value;
        var listUrl = $"/api/fabrics?type=tur-{suffix}";
        var detailUrl = $"/api/fabrics/{fabric.Id}";

        await using var scope = appFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cache = scope.ServiceProvider.GetRequiredService<ICatalogCache>();
        await db.Database.MigrateAsync();
        db.Set<Fabric>().Add(fabric);
        await db.SaveChangesAsync();
        cache.InvalidateFabrics();

        try
        {
            using var client = appFactory.CreateClient();

            await AssertPriceAsync(client, 100m);

            await db.Set<Fabric>().Where(f => f.Id == fabric.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.PricePerMeter, 250m));

            await AssertPriceAsync(client, 100m);

            cache.InvalidateFabrics();

            await AssertPriceAsync(client, 250m);
        }
        finally
        {
            await db.Set<Fabric>().Where(f => f.Id == fabric.Id).ExecuteDeleteAsync();
            cache.InvalidateFabrics();
        }

        async Task AssertPriceAsync(HttpClient client, decimal expectedPrice)
        {
            using var list = await GetJsonAsync(client, listUrl);
            var item = Assert.Single(list.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(expectedPrice, item.GetProperty("pricePerMeter").GetDecimal());

            using var detail = await GetJsonAsync(client, detailUrl);
            Assert.Equal(expectedPrice, detail.RootElement.GetProperty("pricePerMeter").GetDecimal());
        }
    }

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
