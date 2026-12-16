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

public sealed class ProductEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private WebApplicationFactory<Program> CreateFactory() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
        });

    [Fact]
    public async Task ListProducts_filters_sorts_paginates_and_hides_inactive_items()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var baseTime = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        var activeCat = Category.Create($"Elbise-{suffix}", $"elbise-{suffix}", 1, isActive: true).Value;
        var passiveCat = Category.Create($"PasifKat-{suffix}", $"pasifkat-{suffix}", 2, isActive: false).Value;

        var cheap = Product.Create(activeCat.Id, $"A-Ucuz-{suffix}", $"a-ucuz-{suffix}", "Açıklama", 500m, null, baseTime, true).Value;
        cheap.AddVariant("M", 3);
        cheap.AddVariant("L", 0);
        cheap.AddImage("/uploads/products/second.webp", 2);
        cheap.AddImage("/uploads/products/first.webp", 0);

        var expensiveNoImg = Product.Create(activeCat.Id, $"B-Pahali-{suffix}", $"b-pahali-{suffix}", null, 1500m, null, baseTime.AddHours(2), true).Value;
        expensiveNoImg.AddVariant("M", 0);
        expensiveNoImg.AddVariant("S", 2);

        var passiveProduct = Product.Create(activeCat.Id, $"PasifUrun-{suffix}", $"pasif-urun-{suffix}", null, 700m, null, baseTime.AddHours(3), false).Value;
        passiveProduct.AddVariant("M", 5);

        var inPassiveCat = Product.Create(passiveCat.Id, $"PasifKatUrun-{suffix}", $"pasif-kat-urun-{suffix}", null, 700m, null, baseTime.AddHours(4), true).Value;
        inPassiveCat.AddVariant("M", 5);

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().AddRange(activeCat, passiveCat);
            db.Set<Product>().AddRange(cheap, expensiveNoImg, passiveProduct, inPassiveCat);
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }

        try
        {
            using var client = appFactory.CreateClient();

            // Kategori filtresi (büyük harf duyarsız) + varsayılan newest sıralama; pasif ürün ve pasif kategorideki ürün yok.
            using (var res = await client.GetAsync($"/api/products?category={activeCat.Slug.Value.ToUpperInvariant()}"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(1, doc.RootElement.GetProperty("page").GetInt32());
                Assert.Equal(24, doc.RootElement.GetProperty("pageSize").GetInt32());
                Assert.Equal(2, doc.RootElement.GetProperty("totalCount").GetInt32());

                var items = doc.RootElement.GetProperty("items");
                Assert.Equal(2, items.GetArrayLength());
                // newest: expensiveNoImg daha yeni
                Assert.Equal(expensiveNoImg.Id, items[0].GetProperty("id").GetGuid());
                Assert.False(items[0].TryGetProperty("imageUrl", out _));
                Assert.True(items[0].GetProperty("inStock").GetBoolean());

                Assert.Equal(cheap.Id, items[1].GetProperty("id").GetGuid());
                Assert.Equal("/uploads/products/first.webp", items[1].GetProperty("imageUrl").GetString());
            }

            // Beden filtresi (harf duyarsız, yalnızca stok > 0 olanlar) + fiyat aralığı + priceAsc
            using (var res = await client.GetAsync($"/api/products?category={activeCat.Slug.Value}&size=m&minPrice=500&maxPrice=1500&sort=priceAsc"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(1, doc.RootElement.GetProperty("totalCount").GetInt32());
                Assert.Equal(cheap.Id, doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
            }

            // Bilinmeyen kategori slug'ı hata değil, boş liste döner.
            using (var res = await client.GetAsync("/api/products?category=olmayan-kategori"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(0, doc.RootElement.GetProperty("totalCount").GetInt32());
                Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var productIds = new[] { cheap.Id, expensiveNoImg.Id, passiveProduct.Id, inPassiveCat.Id };
            var catIds = new[] { activeCat.Id, passiveCat.Id };
            await db.Set<Product>().Where(p => productIds.Contains(p.Id)).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => catIds.Contains(c.Id)).ExecuteDeleteAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }
    }

    [Fact]
    public async Task GetProduct_returns_detail_with_ordered_variants_and_images()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var product = Product.Create(category.Id, $"Detay-{suffix}", $"detay-{suffix}", null, 899.90m, null, DateTimeOffset.UtcNow, true).Value;
        product.AddVariant("40", 2);
        product.AddVariant("XL", 0);
        product.AddVariant("S", 3);
        product.AddVariant("36", 1);
        product.AddVariant("OZEL", 1);
        product.AddVariant("XS", 2);
        product.AddImage("/uploads/products/b.webp", 2);
        product.AddImage("/uploads/products/a.webp", 0);

        var passive = Product.Create(category.Id, $"Pasif-{suffix}", $"pasif-{suffix}", null, 100m, null, DateTimeOffset.UtcNow, false).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            db.Set<Product>().AddRange(product, passive);
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }

        try
        {
            using var client = appFactory.CreateClient();

            using (var res = await client.GetAsync($"/api/products/{product.Id}"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                Assert.Equal(product.Id, root.GetProperty("id").GetGuid());
                Assert.False(root.TryGetProperty("description", out _));
                Assert.True(root.TryGetProperty("garmentTemplateId", out var templateProp));
                Assert.Equal(JsonValueKind.Null, templateProp.ValueKind);

                var sizes = root.GetProperty("variants").EnumerateArray()
                    .Select(v => v.GetProperty("size").GetString())
                    .ToList();
                Assert.Equal(["XS", "S", "XL", "36", "40", "OZEL"], sizes);

                var xlStock = root.GetProperty("variants").EnumerateArray()
                    .Single(v => v.GetProperty("size").GetString() == "XL")
                    .GetProperty("stockQuantity").GetInt32();
                Assert.Equal(0, xlStock);

                var urls = root.GetProperty("images").EnumerateArray()
                    .Select(i => i.GetProperty("url").GetString())
                    .ToList();
                Assert.Equal(["/uploads/products/a.webp", "/uploads/products/b.webp"], urls);
            }

            // Pasif ürün 404
            using (var res = await client.GetAsync($"/api/products/{passive.Id}"))
            {
                Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal("Catalog.ProductNotFound", doc.RootElement.GetProperty("code").GetString());
            }

            // Olmayan ürün 404
            using (var res = await client.GetAsync($"/api/products/{Guid.NewGuid()}"))
            {
                Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var productIds = new[] { product.Id, passive.Id };
            await db.Set<Product>().Where(p => productIds.Contains(p.Id)).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }
    }

    [Theory]
    [InlineData("/api/products?pageSize=49", "pageSize")]
    [InlineData("/api/products?page=0", "page")]
    [InlineData("/api/products?minPrice=500&maxPrice=200", "minPrice")]
    [InlineData("/api/products?minPrice=-1", "minPrice")]
    [InlineData("/api/products?sort=unknown", "sort")]
    [InlineData("/api/products?page=abc", "page")]
    public async Task ListProducts_returns_400_with_turkish_errors_for_invalid_query(string url, string expectedField)
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty(expectedField, out var fieldErrors));
        Assert.NotEmpty(fieldErrors.EnumerateArray().ToList());
    }
}
