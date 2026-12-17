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
using SkiaSharp;

namespace EsraAtolye.IntegrationTests.Catalog.Workshop;

/// <summary>
/// Dokuz Esra paneli katalog ucunun tamamı için yetki matrisini doğrular:
/// token'sız 401, Customer 403, Workshop ve Admin 2xx.
/// </summary>
public sealed class WorkshopAuthorizationTests(AuthorizationFixture authFixture)
    : IClassFixture<AuthorizationFixture>, IDisposable
{
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        "esra-atolye-workshop-auth-tests",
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

    public static TheoryData<string> NineEndpoints =>
    [
        "GET /api/workshop/products",
        "POST /api/workshop/products",
        "PUT /api/workshop/products/{id}",
        "PATCH /api/workshop/products/{id}/status",
        "GET /api/workshop/fabrics",
        "POST /api/workshop/fabrics",
        "PUT /api/workshop/fabrics/{id}",
        "PATCH /api/workshop/fabrics/{id}/status",
        "POST /api/workshop/uploads"
    ];

    public static TheoryData<string, string> AuthorizedRoleEndpointMatrix()
    {
        var data = new TheoryData<string, string>();
        foreach (var role in new[] { Roles.Workshop, Roles.Admin })
        {
            foreach (var row in NineEndpoints)
            {
                data.Add(role, (string)row[0]);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(NineEndpoints))]
    public async Task Endpoint_returns_401_without_token(string endpointKey)
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var request = BuildRequest(endpointKey, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "anon");
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(NineEndpoints))]
    public async Task Endpoint_returns_403_for_customer(string endpointKey)
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Customer));

        using var request = BuildRequest(endpointKey, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "cust");
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(AuthorizedRoleEndpointMatrix))]
    public async Task Endpoint_returns_2xx_for_workshop_and_admin(string role, string endpointKey)
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"YetkiKat-{suffix}", $"yetki-kat-{suffix}", 1, isActive: true).Value;
        var product = Product.Create(
            category.Id, $"Yetki Ürün {suffix}", $"yetki-urun-{suffix}", null, 500m, null, DateTimeOffset.UtcNow, true).Value;
        product.AddVariant("M", 5);
        var fabric = Fabric.Create(
            $"Yetki Kumaş {suffix}", "Keten", "Bej", "%100 keten", StretchLevel.None, ThicknessLevel.Medium, 250m, null, 10m, true).Value;

        var createdProductIds = new List<Guid>();
        var createdFabricIds = new List<Guid>();

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            db.Set<Product>().Add(product);
            db.Set<Fabric>().Add(fabric);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(role));

            using var request = BuildRequest(endpointKey, category.Id, product.Id, fabric.Id, suffix);
            using var response = await client.SendAsync(request);

            var statusCode = (int)response.StatusCode;
            Assert.True(
                statusCode is >= 200 and < 300,
                $"{role} için {endpointKey} 2xx bekleniyordu, {statusCode} döndü.");

            if (endpointKey == "POST /api/workshop/products")
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                createdProductIds.Add(doc.RootElement.GetProperty("id").GetGuid());
            }
            else if (endpointKey == "POST /api/workshop/fabrics")
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                createdFabricIds.Add(doc.RootElement.GetProperty("id").GetGuid());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var allProductIds = createdProductIds.Append(product.Id).ToList();
            await db.Set<Product>().Where(p => allProductIds.Contains(p.Id)).ExecuteDeleteAsync();

            var allFabricIds = createdFabricIds.Append(fabric.Id).ToList();
            await db.Set<Fabric>().Where(f => allFabricIds.Contains(f.Id)).ExecuteDeleteAsync();

            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    private static HttpRequestMessage BuildRequest(
        string endpointKey,
        Guid categoryId,
        Guid productId,
        Guid fabricId,
        string suffix) => endpointKey switch
    {
        "GET /api/workshop/products" => new HttpRequestMessage(HttpMethod.Get, "/api/workshop/products"),
        "POST /api/workshop/products" => new HttpRequestMessage(HttpMethod.Post, "/api/workshop/products")
        {
            Content = JsonContent.Create(new
            {
                categoryId,
                name = $"Yeni Yetki Ürün {suffix}",
                description = (string?)null,
                price = 350m,
                garmentTemplateId = (Guid?)null,
                variants = new[] { new { size = "M", stockQuantity = 3 } },
                imageUrls = Array.Empty<string>()
            })
        },
        "PUT /api/workshop/products/{id}" => new HttpRequestMessage(HttpMethod.Put, $"/api/workshop/products/{productId}")
        {
            Content = JsonContent.Create(new
            {
                categoryId,
                name = $"Güncel Yetki Ürün {suffix}",
                description = (string?)null,
                price = 400m,
                garmentTemplateId = (Guid?)null,
                variants = new[] { new { size = "M", stockQuantity = 4 } },
                imageUrls = Array.Empty<string>()
            })
        },
        "PATCH /api/workshop/products/{id}/status" => new HttpRequestMessage(HttpMethod.Patch, $"/api/workshop/products/{productId}/status")
        {
            Content = JsonContent.Create(new { isActive = false })
        },
        "GET /api/workshop/fabrics" => new HttpRequestMessage(HttpMethod.Get, "/api/workshop/fabrics"),
        "POST /api/workshop/fabrics" => new HttpRequestMessage(HttpMethod.Post, "/api/workshop/fabrics")
        {
            Content = JsonContent.Create(new
            {
                name = $"Yeni Yetki Kumaş {suffix}",
                type = "Keten",
                color = "Bej",
                composition = "%100 keten",
                stretchLevel = "None",
                thicknessLevel = "Medium",
                careInstructions = (string?)null,
                pricePerMeter = 200m,
                stockMeters = 5.5m,
                imageUrls = Array.Empty<string>()
            })
        },
        "PUT /api/workshop/fabrics/{id}" => new HttpRequestMessage(HttpMethod.Put, $"/api/workshop/fabrics/{fabricId}")
        {
            Content = JsonContent.Create(new
            {
                name = $"Güncel Yetki Kumaş {suffix}",
                type = "Keten",
                color = "Ekru",
                composition = "%100 keten",
                stretchLevel = "Low",
                thicknessLevel = "Thin",
                careInstructions = (string?)null,
                pricePerMeter = 220m,
                stockMeters = 8m,
                imageUrls = Array.Empty<string>()
            })
        },
        "PATCH /api/workshop/fabrics/{id}/status" => new HttpRequestMessage(HttpMethod.Patch, $"/api/workshop/fabrics/{fabricId}/status")
        {
            Content = JsonContent.Create(new { isActive = false })
        },
        "POST /api/workshop/uploads" => BuildUploadRequest(),
        _ => throw new ArgumentOutOfRangeException(nameof(endpointKey), endpointKey, "Bilinmeyen uç.")
    };

    private static HttpRequestMessage BuildUploadRequest()
    {
        using var bitmap = new SKBitmap(16, 16);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);

        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(data.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "yetki.png");
        form.Add(new StringContent("Product"), "target");

        return new HttpRequestMessage(HttpMethod.Post, "/api/workshop/uploads") { Content = form };
    }
}
