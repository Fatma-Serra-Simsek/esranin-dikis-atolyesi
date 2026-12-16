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

    [Fact]
    public async Task ListProducts_size_filter_alone_ignores_sizes_out_of_stock()
    {
        var suffix = NewSuffix();
        var size = $"T{suffix}";
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var inStock = CreateProduct(category, "stokta", suffix, 100m);
        inStock.AddVariant(size, 1);
        var soldOut = CreateProduct(category, "tukendi", suffix, 100m);
        soldOut.AddVariant(size, 0);
        soldOut.AddVariant("M", 5);
        var otherSize = CreateProduct(category, "baska-beden", suffix, 100m);
        otherSize.AddVariant("M", 5);

        await WithProductsAsync([category], [inStock, soldOut, otherSize], async client =>
        {
            var (ids, totalCount) = await ListIdsAsync(client, $"/api/products?size={size.ToLowerInvariant()}");

            Assert.Equal([inStock.Id], ids);
            Assert.Equal(1, totalCount);
        });
    }

    [Fact]
    public async Task ListProducts_price_filters_alone_include_boundary_values()
    {
        // numeric(10,2) sınırına yakın ve sıfıra yakın fiyatlar: tek başına fiyat filtresi başka kayıtlarla karışmaz.
        var suffix = NewSuffix();
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var lowest = CreateProduct(category, "en-dusuk", suffix, 0.02m);
        var aboveLowest = CreateProduct(category, "dusuk-ustu", suffix, 0.03m);
        var belowHighest = CreateProduct(category, "yuksek-alti", suffix, 99999998.98m);
        var highest = CreateProduct(category, "en-yuksek", suffix, 99999998.99m);

        await WithProductsAsync([category], [lowest, aboveLowest, belowHighest, highest], async client =>
        {
            var (minOnly, _) = await ListIdsAsync(client, "/api/products?minPrice=99999998.99&pageSize=48");
            Assert.Contains(highest.Id, minOnly);
            Assert.DoesNotContain(belowHighest.Id, minOnly);
            Assert.DoesNotContain(lowest.Id, minOnly);

            var (maxOnly, _) = await ListIdsAsync(client, "/api/products?maxPrice=0.02&pageSize=48");
            Assert.Contains(lowest.Id, maxOnly);
            Assert.DoesNotContain(aboveLowest.Id, maxOnly);
            Assert.DoesNotContain(highest.Id, maxOnly);
        });
    }

    [Fact]
    public async Task ListProducts_combines_category_size_and_price_filters()
    {
        // Her yanlış aday yalnızca tek bir filtreye takılır; filtrelerden biri uygulanmazsa test kırılır.
        var suffix = NewSuffix();
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var otherCategory = Category.Create($"Diger-{suffix}", $"diger-{suffix}", 2, isActive: true).Value;

        var match = CreateProduct(category, "uygun", suffix, 500m);
        match.AddVariant("M", 1);
        var wrongCategory = CreateProduct(otherCategory, "baska-kategori", suffix, 500m);
        wrongCategory.AddVariant("M", 1);
        var wrongSize = CreateProduct(category, "baska-beden", suffix, 500m);
        wrongSize.AddVariant("L", 1);
        var tooCheap = CreateProduct(category, "ucuz", suffix, 399.99m);
        tooCheap.AddVariant("M", 1);
        var tooExpensive = CreateProduct(category, "pahali", suffix, 600.01m);
        tooExpensive.AddVariant("M", 1);

        await WithProductsAsync(
            [category, otherCategory],
            [match, wrongCategory, wrongSize, tooCheap, tooExpensive],
            async client =>
            {
                var (ids, totalCount) = await ListIdsAsync(
                    client, $"/api/products?category={category.Slug.Value}&size=M&minPrice=400&maxPrice=600");

                Assert.Equal([match.Id], ids);
                Assert.Equal(1, totalCount);
            });
    }

    [Theory]
    [InlineData(null, "gamma,alfa,beta")]
    [InlineData("newest", "gamma,alfa,beta")]
    [InlineData("priceAsc", "beta,gamma,alfa")]
    [InlineData("priceDesc", "alfa,gamma,beta")]
    [InlineData("nameAsc", "alfa,beta,gamma")]
    public async Task ListProducts_sorts_by_requested_option(string? sort, string expectedOrder)
    {
        var suffix = NewSuffix();
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var products = new Dictionary<string, Product>
        {
            ["alfa"] = CreateProduct(category, "alfa", suffix, 300m, ageInHours: 2),
            ["beta"] = CreateProduct(category, "beta", suffix, 100m, ageInHours: 3),
            ["gamma"] = CreateProduct(category, "gamma", suffix, 200m, ageInHours: 1)
        };

        await WithProductsAsync([category], [.. products.Values], async client =>
        {
            var sortQuery = sort is null ? string.Empty : $"&sort={sort}";
            var (ids, _) = await ListIdsAsync(client, $"/api/products?category={category.Slug.Value}{sortQuery}");

            Assert.Equal(expectedOrder.Split(',').Select(name => products[name].Id), ids);
        });
    }

    [Fact]
    public async Task ListProducts_returns_requested_page_with_total_count()
    {
        var suffix = NewSuffix();
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var first = CreateProduct(category, "a", suffix, 100m);
        var second = CreateProduct(category, "b", suffix, 200m);
        var third = CreateProduct(category, "c", suffix, 300m);
        var baseUrl = $"/api/products?category={category.Slug.Value}&sort=priceAsc&pageSize=2";

        await WithProductsAsync([category], [third, first, second], async client =>
        {
            var (firstPage, firstTotal) = await ListIdsAsync(client, $"{baseUrl}&page=1");
            Assert.Equal([first.Id, second.Id], firstPage);
            Assert.Equal(3, firstTotal);

            using (var response = await client.GetAsync($"{baseUrl}&page=2"))
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                Assert.Equal(2, doc.RootElement.GetProperty("page").GetInt32());
                Assert.Equal(2, doc.RootElement.GetProperty("pageSize").GetInt32());
                Assert.Equal(3, doc.RootElement.GetProperty("totalCount").GetInt32());
                var item = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
                Assert.Equal(third.Id, item.GetProperty("id").GetGuid());
            }

            var (pastEnd, pastEndTotal) = await ListIdsAsync(client, $"{baseUrl}&page=3");
            Assert.Empty(pastEnd);
            Assert.Equal(3, pastEndTotal);
        });
    }

    [Fact]
    public async Task ListProducts_accepts_maximum_page_size_48()
    {
        var suffix = NewSuffix();
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var products = Enumerable.Range(1, 49)
            .Select(i => CreateProduct(category, $"urun-{i}", suffix, i))
            .ToArray();

        await WithProductsAsync([category], products, async client =>
        {
            var (ids, totalCount) = await ListIdsAsync(
                client, $"/api/products?category={category.Slug.Value}&pageSize=48");

            Assert.Equal(48, ids.Count);
            Assert.Equal(49, totalCount);
        });
    }

    [Fact]
    public async Task GetProduct_returns_404_when_category_is_inactive()
    {
        var suffix = NewSuffix();
        var category = Category.Create($"Pasif-{suffix}", $"pasif-{suffix}", 1, isActive: false).Value;
        var product = CreateProduct(category, "aktif-urun", suffix, 100m);

        await WithProductsAsync([category], [product], async client =>
        {
            using var response = await client.GetAsync($"/api/products/{product.Id}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("Catalog.ProductNotFound", doc.RootElement.GetProperty("code").GetString());
        });
    }

    [Theory]
    [InlineData("/api/products?pageSize=49", "pageSize", "Sayfa boyutu 1 ile 48 arasında olmalı.")]
    [InlineData("/api/products?page=0", "page", "Sayfa numarası 1 veya daha büyük olmalı.")]
    [InlineData("/api/products?minPrice=500&maxPrice=200", "minPrice", "En düşük fiyat, en yüksek fiyattan büyük olamaz.")]
    [InlineData("/api/products?minPrice=-1", "minPrice", "En düşük fiyat negatif olamaz.")]
    [InlineData("/api/products?sort=unknown", "sort", "Geçersiz sıralama değeri. Kullanılabilir değerler: newest, priceAsc, priceDesc, nameAsc.")]
    [InlineData("/api/products?page=abc", "page", "'abc' değeri 'page' alanı için geçersiz.")]
    public async Task ListProducts_returns_400_with_turkish_errors_for_invalid_query(
        string url, string expectedField, string expectedMessage)
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty(expectedField, out var fieldErrors));
        Assert.Contains(expectedMessage, fieldErrors.EnumerateArray().Select(e => e.GetString()));
    }

    private static string NewSuffix() => Guid.NewGuid().ToString("N")[..8];

    private static Product CreateProduct(
        Category category, string name, string suffix, decimal price, int ageInHours = 0) =>
        Product.Create(
            category.Id,
            $"{name}-{suffix}",
            $"{name}-{suffix}",
            null,
            price,
            null,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero).AddHours(-ageInHours),
            isActive: true).Value;

    /// <summary>Verilen kayıtları ekler, testi çalıştırır ve yalnızca bu kayıtları siler.</summary>
    private async Task WithProductsAsync(Category[] categories, Product[] products, Func<HttpClient, Task> test)
    {
        using var appFactory = CreateFactory();
        await using var scope = appFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        db.Set<Category>().AddRange(categories);
        db.Set<Product>().AddRange(products);
        await db.SaveChangesAsync();

        try
        {
            using var client = appFactory.CreateClient();
            await test(client);
        }
        finally
        {
            var productIds = products.Select(p => p.Id).ToArray();
            var categoryIds = categories.Select(c => c.Id).ToArray();
            await db.Set<Product>().Where(p => productIds.Contains(p.Id)).ExecuteDeleteAsync();
            await db.Set<Category>().Where(c => categoryIds.Contains(c.Id)).ExecuteDeleteAsync();
        }
    }

    private static async Task<(List<Guid> Ids, int TotalCount)> ListIdsAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = doc.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToList();
        return (ids, doc.RootElement.GetProperty("totalCount").GetInt32());
    }
}
