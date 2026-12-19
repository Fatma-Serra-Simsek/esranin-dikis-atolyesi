using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Common;

/// <summary>
/// G5 alışveriş testleri (g5-19) için ortak kurulum: Testing ortamı, Fake ödeme sağlayıcısı,
/// bellekteki e-posta gönderici ve test içinde oluşturulan kullanıcılar. User-secrets, seed ve dış servis kullanılmaz.
/// </summary>
public static class ShoppingTestHost
{
    public const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";
    public const string FrontendOrigin = "http://localhost:5173";
    public const string CallbackPath = "/api/payments/iyzico/callback";

    public static WebApplicationFactory<Program> Create(WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.UseSetting("Notifications:WorkshopEmail", "esra@example.test");
            builder.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin);
            builder.DisableCatalogSeed();
        });

    public static HttpClient CreateClient(WebApplicationFactory<Program> appFactory) =>
        appFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public static async Task EnsureDatabaseReadyAsync(WebApplicationFactory<Program> appFactory)
    {
        await using var scope = appFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await IdentitySeeder.SeedAsync(appFactory.Services);
    }

    public static async Task<(Guid UserId, string Token, string Email)> RegisterUserAsync(HttpClient client)
    {
        var email = $"g5-{Guid.NewGuid():N}@example.com";
        using var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Test Müşterisi"
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return (
            doc.RootElement.GetProperty("user").GetProperty("id").GetGuid(),
            doc.RootElement.GetProperty("accessToken").GetString()!,
            email);
    }

    public static HttpRequestMessage Authorized(HttpMethod method, string url, string token, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }

        return req;
    }

    public static object AddressBody(string title = "Ev", bool isDefault = true) => new
    {
        title,
        fullName = "Ayşe Yılmaz",
        phone = "+90 555 111 22 33",
        city = "İstanbul",
        district = "Kadıköy",
        addressLine = "Moda Cad. No:10",
        isDefault
    };

    public static async Task<Guid> CreateAddressAsync(HttpClient client, string token, string title = "Ev", bool isDefault = true)
    {
        using var req = Authorized(HttpMethod.Post, "/api/addresses", token, AddressBody(title, isDefault));
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    public static async Task<(Guid ProductId, Guid VariantId)> SeedVariantAsync(
        WebApplicationFactory<Program> appFactory,
        decimal price = 600m,
        int stock = 5)
    {
        using var scope = appFactory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var category = Category.Create($"Kat {suffix}", $"kat-{suffix}", 1, true).Value;
        var product = Product.Create(category.Id, $"Keten Elbise {suffix}", $"keten-{suffix}", null, price, null, DateTimeOffset.UtcNow).Value;
        var variant = product.AddVariant("M", stock).Value;

        db.Set<Category>().Add(category);
        db.Set<Product>().Add(product);
        await db.SaveChangesAsync();

        return (product.Id, variant.Id);
    }

    public static async Task AddToCartAsync(HttpClient client, string token, Guid variantId, int quantity)
    {
        using var req = Authorized(HttpMethod.Post, "/api/cart/items", token, new { productVariantId = variantId, quantity });
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    public static async Task<(Guid OrderId, Guid PaymentId, decimal Amount)> CheckoutAsync(HttpClient client, string token, Guid addressId)
    {
        using var req = Authorized(HttpMethod.Post, "/api/checkout", token, new { addressId });
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return (
            doc.RootElement.GetProperty("orderId").GetGuid(),
            doc.RootElement.GetProperty("paymentId").GetGuid(),
            doc.RootElement.GetProperty("amount").GetDecimal());
    }

    /// <summary>Fake sağlayıcının geri dönüşü; mode: success, fail, bad-signature, tampered-price.</summary>
    public static async Task<HttpResponseMessage> CallbackAsync(HttpClient client, Guid paymentId, string mode)
    {
        using var content = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{paymentId}:{mode}")]);
        return await client.PostAsync(CallbackPath, content);
    }
}
