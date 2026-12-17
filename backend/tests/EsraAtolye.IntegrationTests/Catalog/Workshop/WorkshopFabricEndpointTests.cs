using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using EsraAtolye.IntegrationTests.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Catalog.Workshop;

public sealed class WorkshopFabricEndpointTests(AuthorizationFixture authFixture)
    : IClassFixture<AuthorizationFixture>, IDisposable
{
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        "esra-atolye-workshop-fabrics-tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
            builder.UseSetting("Storage:LocalRoot", _tempRoot);
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
        });

    private string CreateStoredImage(string folder, string fileName)
    {
        var dir = Path.Combine(_tempRoot, folder);
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, fileName), [0x52, 0x49, 0x46, 0x46]);
        return $"/uploads/{folder}/{fileName}";
    }

    [Fact]
    public async Task Create_update_status_and_list_workshop_fabrics_work_end_to_end()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var img1 = CreateStoredImage("fabrics", $"f1-{suffix}.webp");
        var img2 = CreateStoredImage("fabrics", $"f2-{suffix}.webp");
        Guid? fabricId = null;

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            // 1. Oluştur (201)
            using (var createRes = await client.PostAsJsonAsync("/api/workshop/fabrics", new
                   {
                       name = $"Bej Keten {suffix}",
                       type = "Keten",
                       color = "Bej",
                       composition = "%100 keten",
                       stretchLevel = "None",
                       thicknessLevel = "Medium",
                       careInstructions = "30°C'de yıkayın.",
                       pricePerMeter = 320.50m,
                       stockMeters = 18.5m,
                       imageUrls = new[] { img1, img2 }
                   }))
            {
                Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
                using var doc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                fabricId = root.GetProperty("id").GetGuid();
                Assert.True(root.GetProperty("isActive").GetBoolean());
                Assert.Equal(18.5m, root.GetProperty("stockMeters").GetDecimal());
                var urls = root.GetProperty("images").EnumerateArray().Select(i => i.GetProperty("url").GetString()).ToList();
                Assert.Equal([img1, img2], urls);
            }

            // 2. Güncelle (200) — görsel sırası ters çevrildi
            using (var updateRes = await client.PutAsJsonAsync($"/api/workshop/fabrics/{fabricId}", new
                   {
                       name = $"Bej Keten Güncel {suffix}",
                       type = "Keten",
                       color = "Ekru",
                       composition = "%95 keten, %5 elastan",
                       stretchLevel = "Low",
                       thicknessLevel = "Thin",
                       careInstructions = (string?)null,
                       pricePerMeter = 350m,
                       stockMeters = 0m,
                       imageUrls = new[] { img2, img1 }
                   }))
            {
                Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
                using var doc = JsonDocument.Parse(await updateRes.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                Assert.Equal("Low", root.GetProperty("stretchLevel").GetString());
                Assert.Equal("Thin", root.GetProperty("thicknessLevel").GetString());
                Assert.False(root.TryGetProperty("careInstructions", out _));
                var images = root.GetProperty("images").EnumerateArray().ToList();
                Assert.Equal([img2, img1], images.Select(i => i.GetProperty("url").GetString()).ToList());
                Assert.Equal([0, 1], images.Select(i => i.GetProperty("sortOrder").GetInt32()).ToList());
            }

            // 3. Pasifleştir (204)
            using (var statusRes = await client.PatchAsJsonAsync(
                       $"/api/workshop/fabrics/{fabricId}/status",
                       new { isActive = false }))
            {
                Assert.Equal(HttpStatusCode.NoContent, statusRes.StatusCode);
            }

            // 4. Panel listesinde isActive=false ile görünür, isActive=true ile görünmez
            using (var listRes = await client.GetAsync($"/api/workshop/fabrics?search={suffix}&isActive=false"))
            {
                Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
                using var doc = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync());
                var item = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
                Assert.Equal(fabricId, item.GetProperty("id").GetGuid());
                Assert.False(item.GetProperty("isActive").GetBoolean());
            }

            using (var activeListRes = await client.GetAsync($"/api/workshop/fabrics?search={suffix}&isActive=true"))
            {
                Assert.Equal(HttpStatusCode.OK, activeListRes.StatusCode);
                using var doc = JsonDocument.Parse(await activeListRes.Content.ReadAsStringAsync());
                Assert.Empty(doc.RootElement.GetProperty("items").EnumerateArray());
            }
        }
        finally
        {
            if (fabricId.HasValue)
            {
                await using var scope = appFactory.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Set<Fabric>().Where(f => f.Id == fabricId.Value).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task CreateFabric_returns_400_for_invalid_enums_zero_price_negative_stock_and_wrong_image_folder()
    {
        using var appFactory = CreateFactory();
        var productImage = CreateStoredImage("products", "urun.webp");

        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using var res = await client.PostAsJsonAsync("/api/workshop/fabrics", new
        {
            name = "Hatalı Kumaş",
            type = "Keten",
            color = "Bej",
            composition = "%100 keten",
            stretchLevel = "InvalidStretch",
            thicknessLevel = "InvalidThickness",
            careInstructions = (string?)null,
            pricePerMeter = 0m,
            stockMeters = -1.5m,
            imageUrls = new[] { productImage }
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Contains(errors.GetProperty("stretchLevel").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
        Assert.Contains(errors.GetProperty("thicknessLevel").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
        Assert.Contains(errors.GetProperty("pricePerMeter").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
        Assert.Contains(errors.GetProperty("stockMeters").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
        Assert.Contains("Görsel bulunamadı; yeniden yükleyin.", errors.GetProperty("imageUrls").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task CreateFabric_returns_400_for_more_than_four_images()
    {
        using var appFactory = CreateFactory();
        var images = Enumerable.Range(1, 5)
            .Select(i => CreateStoredImage("fabrics", $"kumas-{i}.webp"))
            .ToArray();

        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using var res = await client.PostAsJsonAsync("/api/workshop/fabrics", new
        {
            name = "Fazla Görselli Kumaş",
            type = "Keten",
            color = "Bej",
            composition = "%100 keten",
            stretchLevel = "Low",
            thicknessLevel = "Medium",
            careInstructions = (string?)null,
            pricePerMeter = 320m,
            stockMeters = 10m,
            imageUrls = images
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Contains("En fazla 4 görsel eklenebilir.", errors.GetProperty("imageUrls").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task WorkshopFabric_put_and_patch_return_404_for_missing_id()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        // Olmayan id ile PUT → 404
        using (var putRes = await client.PutAsJsonAsync($"/api/workshop/fabrics/{Guid.NewGuid()}", new
               {
                   name = "Olmayan Kumaş",
                   type = "Keten",
                   color = "Bej",
                   composition = "%100 keten",
                   stretchLevel = "None",
                   thicknessLevel = "Medium",
                   careInstructions = (string?)null,
                   pricePerMeter = 300m,
                   stockMeters = 5m,
                   imageUrls = Array.Empty<string>()
               }))
        {
            Assert.Equal(HttpStatusCode.NotFound, putRes.StatusCode);
            using var doc = JsonDocument.Parse(await putRes.Content.ReadAsStringAsync());
            Assert.Equal("Catalog.FabricNotFound", doc.RootElement.GetProperty("code").GetString());
        }

        // Olmayan id ile PATCH → 404
        using (var statusRes = await client.PatchAsJsonAsync(
                   $"/api/workshop/fabrics/{Guid.NewGuid()}/status",
                   new { isActive = false }))
        {
            Assert.Equal(HttpStatusCode.NotFound, statusRes.StatusCode);
            using var doc = JsonDocument.Parse(await statusRes.Content.ReadAsStringAsync());
            Assert.Equal("Catalog.FabricNotFound", doc.RootElement.GetProperty("code").GetString());
        }
    }
}
