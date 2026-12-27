using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.Infrastructure.Notifications;
using EsraAtolye.Infrastructure.Payments;
using EsraAtolye.Infrastructure.Tailoring.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Common;

/// <summary>
/// G7 testleri için ortak kurulum (g7-01 – g7-05, g7-16): Testing ortamı, Fake ödeme sağlayıcısı, bellekteki e-posta
/// gönderici, şablon seed'i açık; kullanıcılar ve kumaşlar test içinde oluşturulur. User-secrets ve dış servis kullanılmaz.
/// </summary>
public sealed class G7TestHost : IAsyncDisposable
{
    public const string WorkshopEmail = "esra@example.test";
    private const string TestPassword = "Guclu.Sifre123";

    /// <summary>Elbise: yuvarlak yaka, kısa kol, mini, cepsiz, fermuar (seed'deki sabit seçenekler).</summary>
    private static readonly Guid[] DressOptions =
        [Option(2, 1, 1), Option(2, 2, 1), Option(2, 3, 1), Option(2, 4, 1), Option(2, 5, 1)];

    private static readonly object[] DressMeasurements =
    [
        new { measurementCode = "bust", valueCm = 90 },
        new { measurementCode = "waist", valueCm = 72.5 },
        new { measurementCode = "hip", valueCm = 98 },
        new { measurementCode = "shoulder-width", valueCm = 40 },
        new { measurementCode = "shoulder-to-ankle", valueCm = 130 }
    ];

    private G7TestHost(WebApplicationFactory<Program> app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    public WebApplicationFactory<Program> App { get; }

    public HttpClient Client { get; }

    public InMemoryEmailSender Emails => App.Services.GetRequiredService<InMemoryEmailSender>();

    public FakePaymentGateway Gateway => App.Services.GetRequiredService<FakePaymentGateway>();

    public static async Task<G7TestHost> CreateAsync(WebApplicationFactory<Program> factory)
    {
        var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", ShoppingTestHost.TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.UseSetting("Notifications:WorkshopEmail", WorkshopEmail);
            builder.UseSetting("Cors:AllowedOrigins:0", ShoppingTestHost.FrontendOrigin);
            builder.UseSetting(TailoringSeeder.ConfigurationKey, "true");
            builder.DisableCatalogSeed();
        });

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        await IdentitySeeder.SeedAsync(app.Services);
        await TailoringSeeder.SeedAsync(app.Services);
        return new G7TestHost(app, ShoppingTestHost.CreateClient(app));
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await App.DisposeAsync();
    }

    private static Guid Option(int template, int group, int order) =>
        Guid.Parse($"7e3a1c10-5d2b-4f6a-9c02-00000000{template}{group}{order:D2}");

    // ---------------------------------------------------------------- kullanıcılar

    public async Task<string> CreateStaffTokenAsync(string role = Roles.Workshop)
    {
        var email = $"g7-{role.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FullName = "Test Atölye",
                IsFrozen = false,
                CreatedAt = DateTimeOffset.UtcNow
            };
            Assert.True((await userManager.CreateAsync(user, TestPassword)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        }

        using var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    public Task<(Guid UserId, string Token, string Email)> RegisterCustomerAsync() => ShoppingTestHost.RegisterUserAsync(Client);

    // ---------------------------------------------------------------- HTTP

    public async Task<(HttpStatusCode Status, JsonDocument Body)> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        using var req = token is null
            ? new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) }
            : ShoppingTestHost.Authorized(method, url, token, body);
        using var res = await Client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        return (res.StatusCode, JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text));
    }

    public async Task<JsonDocument> ExpectAsync(HttpStatusCode expected, HttpMethod method, string url, string? token, object? body = null)
    {
        var (status, doc) = await SendAsync(method, url, token, body);
        Assert.True(expected == status, $"{method} {url}: {status} {doc.RootElement}");
        return doc;
    }

    public static string? ErrorCode(JsonDocument problem) =>
        problem.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;

    // ---------------------------------------------------------------- veri

    public async Task<Guid> CreateFabricAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var fabric = Fabric.Create($"Lacivert Krep {suffix}", "Krep", "Lacivert", "%100 polyester",
            StretchLevel.Low, ThicknessLevel.Medium, null, 300m, 12m, isActive: true).Value;
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<Fabric>().Add(fabric);
        await db.SaveChangesAsync();
        return fabric.Id;
    }

    public Task<(Guid ProductId, Guid VariantId)> SeedVariantAsync(decimal price = 600m, int stock = 5) =>
        ShoppingTestHost.SeedVariantAsync(App, price, stock);

    public async Task<int> StockOfAsync(Guid variantId)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Set<ProductVariant>().AsNoTracking().Where(v => v.Id == variantId).Select(v => v.StockQuantity).SingleAsync();
    }

    public async Task<Guid> CreateCustomOrderAsync(string customerToken, Guid fabricId)
    {
        using var doc = await ExpectAsync(HttpStatusCode.Created, HttpMethod.Post, "/api/custom-orders", customerToken, new
        {
            templateId = TailoringSeeder.DressTemplateId,
            fabricId,
            optionIds = DressOptions,
            measurements = DressMeasurements
        });
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    public async Task QuoteAsync(string staffToken, Guid customOrderId, decimal price = 2000m, int deliveryDays = 14)
    {
        using var _ = await ExpectAsync(HttpStatusCode.Created, HttpMethod.Post, $"/api/workshop/custom-orders/{customOrderId}/quote",
            staffToken, new { price, deliveryDays, note = "Astar dahil." });
    }

    public async Task ApproveAsync(string customerToken, Guid customOrderId)
    {
        using var _ = await ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/custom-orders/{customOrderId}/approve", customerToken);
    }

    public async Task AddCustomOrderToCartAsync(string customerToken, Guid customOrderId)
    {
        using var _ = await ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, "/api/cart/custom-orders", customerToken, new { customOrderId });
    }

    /// <summary>Talep → teklif → onay → sepete ekleme; Approved ve sepette özel sipariş döner.</summary>
    public async Task<Guid> ApprovedCustomOrderInCartAsync(string customerToken, string staffToken, decimal price = 2000m)
    {
        var fabricId = await CreateFabricAsync();
        var id = await CreateCustomOrderAsync(customerToken, fabricId);
        await QuoteAsync(staffToken, id, price);
        await ApproveAsync(customerToken, id);
        await AddCustomOrderToCartAsync(customerToken, id);
        return id;
    }

    public async Task<(Guid OrderId, Guid PaymentId)> CheckoutAndPayAsync(string customerToken, string? shippingMode = null, string mode = "success")
    {
        var addressId = await ShoppingTestHost.CreateAddressAsync(Client, customerToken);
        using var doc = await ExpectAsync(HttpStatusCode.Created, HttpMethod.Post, "/api/checkout", customerToken, new { addressId, shippingMode });
        var orderId = doc.RootElement.GetProperty("orderId").GetGuid();
        var paymentId = doc.RootElement.GetProperty("paymentId").GetGuid();
        using var callback = await ShoppingTestHost.CallbackAsync(Client, paymentId, mode);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        return (orderId, paymentId);
    }

    public async Task<string> CustomOrderStatusAsync(string staffToken, Guid customOrderId)
    {
        using var doc = await ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/custom-orders/{customOrderId}", staffToken);
        return doc.RootElement.GetProperty("status").GetString()!;
    }

    public async Task<JsonDocument> SetCustomOrderStatusAsync(string staffToken, Guid customOrderId, string status, string? trackingNo = null,
        HttpStatusCode expected = HttpStatusCode.OK) =>
        await ExpectAsync(expected, HttpMethod.Post, $"/api/workshop/custom-orders/{customOrderId}/status", staffToken, new { status, trackingNo });

    public async Task<JsonDocument> SetOrderStatusAsync(string staffToken, Guid orderId, string status, string? trackingNo = null,
        HttpStatusCode expected = HttpStatusCode.OK) =>
        await ExpectAsync(expected, HttpMethod.Post, $"/api/workshop/orders/{orderId}/status", staffToken, new { status, trackingNo });

    /// <summary>Testte süresi dolmuş teklif: quotes.valid_until geçmişe çekilir (g7-16; yeni test paketi eklenmez).</summary>
    public async Task ExpireQuotesAsync(Guid customOrderId)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE tailoring.quotes SET valid_until = now() - interval '1 hour' WHERE custom_order_id = {customOrderId}");
    }

    public async Task<IReadOnlyList<(string ItemRef, string Type, decimal Amount, bool Refunded)>> PaymentItemsAsync(Guid paymentId)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var payment = await db.Set<EsraAtolye.Domain.Payments.Payment>().AsNoTracking().SingleAsync(p => p.Id == paymentId);
        return payment.Items.Select(i => (i.ItemRef, i.ItemType.ToString(), i.Amount, i.RefundedAt.HasValue)).ToArray();
    }

    public async Task<string> PaymentStatusAsync(Guid paymentId)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Set<EsraAtolye.Domain.Payments.Payment>().AsNoTracking().SingleAsync(p => p.Id == paymentId)).Status.ToString();
    }
}
