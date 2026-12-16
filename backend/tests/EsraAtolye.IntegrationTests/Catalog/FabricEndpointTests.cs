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

    [Theory]
    [InlineData("/api/fabrics?pageSize=49", "pageSize")]
    [InlineData("/api/fabrics?page=0", "page")]
    [InlineData("/api/fabrics?minPrice=400&maxPrice=100", "minPrice")]
    [InlineData("/api/fabrics?maxPrice=-5", "maxPrice")]
    [InlineData("/api/fabrics?minPrice=abc", "minPrice")]
    public async Task ListFabrics_returns_400_with_turkish_errors_for_invalid_query(string url, string expectedField)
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
