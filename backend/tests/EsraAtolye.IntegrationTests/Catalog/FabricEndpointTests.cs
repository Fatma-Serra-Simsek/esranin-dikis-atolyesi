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

public sealed class FabricEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private WebApplicationFactory<Program> CreateFactory() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
        });

    [Fact]
    public async Task ListFabrics_filters_sorts_by_name_and_hides_inactive()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var ketenBej = Fabric.Create(
            $"A-Bej-{suffix}", $"Keten-{suffix}", $"Bej-{suffix}", "%80 pamuk, %20 keten",
            StretchLevel.Low, ThicknessLevel.Medium, "30°C yıkayın.", 300m, 12.5m, isActive: true).Value;
        ketenBej.AddImage("/uploads/fabrics/second.webp", 2);
        ketenBej.AddImage("/uploads/fabrics/first.webp", 0);

        var ketenMaviNoImg = Fabric.Create(
            $"B-Mavi-{suffix}", $"Keten-{suffix}", $"Mavi-{suffix}", "%100 keten",
            StretchLevel.None, ThicknessLevel.Thin, null, 450m, 0m, isActive: true).Value;

        var sifonKirmizi = Fabric.Create(
            $"C-Kirmizi-{suffix}", $"Şifon-{suffix}", $"Kırmızı-{suffix}", "%100 polyester",
            StretchLevel.None, ThicknessLevel.Thin, null, 200m, 5m, isActive: true).Value;

        var passive = Fabric.Create(
            $"Pasif-{suffix}", $"Keten-{suffix}", $"Bej-{suffix}", "%100 pamuk",
            StretchLevel.None, ThicknessLevel.Thin, null, 200m, 10m, isActive: false).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Fabric>().AddRange(ketenMaviNoImg, ketenBej, sifonKirmizi, passive);
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateFabrics();
        }

        try
        {
            using var client = appFactory.CreateClient();

            // type filtresi (harf duyarsız), A-Z sıralama, pasif hariç, görselsizde imageUrl yok
            using (var res = await client.GetAsync($"/api/fabrics?type=keten-{suffix}"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(2, doc.RootElement.GetProperty("totalCount").GetInt32());

                var items = doc.RootElement.GetProperty("items");
                Assert.Equal(ketenBej.Id, items[0].GetProperty("id").GetGuid());
                Assert.Equal("/uploads/fabrics/first.webp", items[0].GetProperty("imageUrl").GetString());
                Assert.True(items[0].GetProperty("inStock").GetBoolean());
                Assert.Equal("Low", items[0].GetProperty("stretchLevel").GetString());
                Assert.Equal("Medium", items[0].GetProperty("thicknessLevel").GetString());

                Assert.Equal(ketenMaviNoImg.Id, items[1].GetProperty("id").GetGuid());
                Assert.False(items[1].TryGetProperty("imageUrl", out _));
                Assert.False(items[1].GetProperty("inStock").GetBoolean());
            }

            // Birleşik filtre: type + color + composition + fiyat aralığı
            using (var res = await client.GetAsync(
                       $"/api/fabrics?type=KETEN-{suffix}&color=bej-{suffix}&composition=PAMUK&minPrice=300&maxPrice=300"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(1, doc.RootElement.GetProperty("totalCount").GetInt32());
                Assert.Equal(ketenBej.Id, doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
            }

            // Türkçe büyük/küçük harf (I/ı, İ/i, Ş/ş) duyarsız eşleşme
            using (var res = await client.GetAsync(
                       $"/api/fabrics?type={Uri.EscapeDataString($"ŞİFON-{suffix}")}&color={Uri.EscapeDataString($"KIRMIZI-{suffix}")}"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal(1, doc.RootElement.GetProperty("totalCount").GetInt32());
                Assert.Equal(sifonKirmizi.Id, doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = new[] { ketenBej.Id, ketenMaviNoImg.Id, sifonKirmizi.Id, passive.Id };
            await db.Set<Fabric>().Where(f => ids.Contains(f.Id)).ExecuteDeleteAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateFabrics();
        }
    }

    [Fact]
    public async Task GetFabric_returns_detail_and_404_for_missing_or_inactive()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var active = Fabric.Create(
            $"Detay-{suffix}", "Keten", "Bej", "%100 keten",
            StretchLevel.High, ThicknessLevel.Thick, "Elde yıkayın.", 320m, 18.5m, isActive: true).Value;
        active.AddImage("/uploads/fabrics/b.webp", 1);
        active.AddImage("/uploads/fabrics/a.webp", 0);

        var passive = Fabric.Create(
            $"Pasif-{suffix}", "Keten", "Bej", "%100 keten",
            StretchLevel.None, ThicknessLevel.Thin, null, 200m, 5m, isActive: false).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Fabric>().AddRange(active, passive);
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateFabrics();
        }

        try
        {
            using var client = appFactory.CreateClient();

            using (var res = await client.GetAsync($"/api/fabrics/{active.Id}"))
            {
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                Assert.Equal(active.Id, root.GetProperty("id").GetGuid());
                Assert.Equal("High", root.GetProperty("stretchLevel").GetString());
                Assert.Equal("Thick", root.GetProperty("thicknessLevel").GetString());
                Assert.Equal("Elde yıkayın.", root.GetProperty("careInstructions").GetString());
                Assert.Equal(18.5m, root.GetProperty("stockMeters").GetDecimal());

                var urls = root.GetProperty("images").EnumerateArray()
                    .Select(i => i.GetProperty("url").GetString())
                    .ToList();
                Assert.Equal(["/uploads/fabrics/a.webp", "/uploads/fabrics/b.webp"], urls);
            }

            using (var res = await client.GetAsync($"/api/fabrics/{passive.Id}"))
            {
                Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal("Catalog.FabricNotFound", doc.RootElement.GetProperty("code").GetString());
            }

            using (var res = await client.GetAsync($"/api/fabrics/{Guid.NewGuid()}"))
            {
                Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = new[] { active.Id, passive.Id };
            await db.Set<Fabric>().Where(f => ids.Contains(f.Id)).ExecuteDeleteAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateFabrics();
        }
    }

    [Fact]
    public async Task ListFabrics_applies_each_filter_alone_case_insensitively()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var match = CreateFabric("uygun", suffix, $"Şifon-{suffix}", $"Kırmızı-{suffix}", $"%100 pamuk-{suffix}", 100m);
        var other = CreateFabric("diger", suffix, $"Keten-{suffix}", $"Bej-{suffix}", $"%100 keten-{suffix}", 100m);

        await WithFabricsAsync([match, other], async client =>
        {
            string[] queries =
            [
                $"type=şifon-{suffix}",
                $"type=ŞİFON-{suffix}",
                $"color=kırmızı-{suffix}",
                $"color=KIRMIZI-{suffix}",
                $"composition=pamuk-{suffix}",
                $"composition=PAMUK-{suffix.ToUpperInvariant()}"
            ];

            foreach (var query in queries)
            {
                var ids = await ListIdsAsync(client, $"/api/fabrics?{query}");
                Assert.True(ids.SequenceEqual([match.Id]), $"Beklenmeyen sonuç: {query}");
            }
        });
    }

    [Theory]
    [InlineData("%100 yapağı", "YAPAĞI")]
    [InlineData("%100 YAPAĞI", "yapağı")]
    [InlineData("%100 viskon", "VİSKON")]
    [InlineData("%100 viskon", "VISKON")]
    [InlineData("%100 AKRİLİK", "akrilik")]
    public async Task ListFabrics_composition_filter_matches_turkish_i_letters(string composition, string search)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var type = $"Tur-{suffix}";
        var match = CreateFabric("uygun", suffix, type, "Bej", composition, 100m);
        var other = CreateFabric("diger", suffix, type, "Bej", "%100 pamuk", 100m);

        await WithFabricsAsync([match, other], async client =>
            Assert.Equal(
                [match.Id],
                await ListIdsAsync(client, $"/api/fabrics?type={type}&composition={Uri.EscapeDataString(search)}")));
    }

    [Fact]
    public async Task ListFabrics_price_filters_include_boundary_values()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var type = $"Tur-{suffix}";
        var low = CreateFabric("a", suffix, type, "Bej", "%100 pamuk", 99.99m);
        var lowerBound = CreateFabric("b", suffix, type, "Bej", "%100 pamuk", 100m);
        var upperBound = CreateFabric("c", suffix, type, "Bej", "%100 pamuk", 200m);
        var high = CreateFabric("d", suffix, type, "Bej", "%100 pamuk", 200.01m);

        await WithFabricsAsync([low, lowerBound, upperBound, high], async client =>
        {
            var url = $"/api/fabrics?type={type}";

            Assert.Equal([lowerBound.Id, upperBound.Id, high.Id], await ListIdsAsync(client, $"{url}&minPrice=100"));
            Assert.Equal([low.Id, lowerBound.Id, upperBound.Id], await ListIdsAsync(client, $"{url}&maxPrice=200"));
            Assert.Equal([lowerBound.Id, upperBound.Id], await ListIdsAsync(client, $"{url}&minPrice=100&maxPrice=200"));
        });
    }

    [Theory]
    [InlineData("/api/fabrics?pageSize=49", "pageSize", "Sayfa boyutu 1 ile 48 arasında olmalı.")]
    [InlineData("/api/fabrics?page=0", "page", "Sayfa numarası 1 veya daha büyük olmalı.")]
    [InlineData("/api/fabrics?minPrice=400&maxPrice=100", "minPrice", "En düşük fiyat, en yüksek fiyattan büyük olamaz.")]
    [InlineData("/api/fabrics?maxPrice=-5", "maxPrice", "En yüksek fiyat negatif olamaz.")]
    [InlineData("/api/fabrics?minPrice=abc", "minPrice", "'abc' değeri 'minPrice' alanı için geçersiz.")]
    public async Task ListFabrics_returns_400_with_turkish_errors_for_invalid_query(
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

    private static Fabric CreateFabric(
        string name, string suffix, string type, string color, string composition, decimal price) =>
        Fabric.Create(
            $"{name}-{suffix}", type, color, composition,
            StretchLevel.None, ThicknessLevel.Thin, null, price, 5m, isActive: true).Value;

    /// <summary>Verilen kayıtları ekler, testi çalıştırır ve yalnızca bu kayıtları siler.</summary>
    private async Task WithFabricsAsync(Fabric[] fabrics, Func<HttpClient, Task> test)
    {
        using var appFactory = CreateFactory();
        await using var scope = appFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        db.Set<Fabric>().AddRange(fabrics);
        await db.SaveChangesAsync();

        try
        {
            using var client = appFactory.CreateClient();
            await test(client);
        }
        finally
        {
            var ids = fabrics.Select(f => f.Id).ToArray();
            await db.Set<Fabric>().Where(f => ids.Contains(f.Id)).ExecuteDeleteAsync();
        }
    }

    private static async Task<List<Guid>> ListIdsAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToList();
    }
}
