using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Notifications;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.Infrastructure.Notifications;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Notifications;

public sealed class OrderPaidEmailIntegrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";

    [Fact]
    public async Task Testing_environment_uses_InMemoryEmailSender_and_queues_two_emails_on_paid_order()
    {
        using var appFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.UseSetting("Notifications:WorkshopEmail", "esra@example.test");
            builder.DisableCatalogSeed();
        });

        using var client = appFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        await using (var initScope = appFactory.Services.CreateAsyncScope())
        {
            await initScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            await IdentitySeeder.SeedAsync(appFactory.Services);
        }

        // Register customer
        var customerEmail = $"eposta-{Guid.NewGuid():N}@example.test";
        using var regRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = customerEmail,
            password = "Guclu.Sifre123",
            fullName = "Zeynep Demir"
        });
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        using var regDoc = JsonDocument.Parse(await regRes.Content.ReadAsStringAsync());
        var token = regDoc.RootElement.GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Seed variant
        Guid variantId;
        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var category = Category.Create($"Kat {suffix}", $"kat-{suffix}", 1, true).Value;
            var product = Product.Create(category.Id, $"Keten Gömlek {suffix}", $"gomlek-{suffix}", null, 800m, null, DateTimeOffset.UtcNow).Value;
            var variant = product.AddVariant("L", 4).Value;
            db.Set<Category>().Add(category);
            db.Set<Product>().Add(product);
            await db.SaveChangesAsync();
            variantId = variant.Id;
        }

        // Address + Cart + Checkout + Callback
        using var addrRes = await client.PostAsJsonAsync("/api/addresses", new
        {
            title = "Ev",
            fullName = "Zeynep Demir",
            phone = "+90 555 222 33 44",
            city = "Ankara",
            district = "Çankaya",
            addressLine = "Tunalı Hilmi Cad. No:5",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.Created, addrRes.StatusCode);
        using var addrDoc = JsonDocument.Parse(await addrRes.Content.ReadAsStringAsync());
        var addressId = addrDoc.RootElement.GetProperty("id").GetGuid();

        using (var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 1 }))
        {
            Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        }

        var emailSender = appFactory.Services.GetRequiredService<InMemoryEmailSender>();
        Assert.IsType<InMemoryEmailSender>(appFactory.Services.GetRequiredService<IEmailSender>());
        emailSender.Clear();

        using var checkoutRes = await client.PostAsJsonAsync("/api/checkout", new { addressId });
        Assert.Equal(HttpStatusCode.Created, checkoutRes.StatusCode);
        using var checkoutDoc = JsonDocument.Parse(await checkoutRes.Content.ReadAsStringAsync());
        var paymentId = checkoutDoc.RootElement.GetProperty("paymentId").GetGuid();

        using var cbContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{paymentId}:success")]);
        using var cbRes = await client.PostAsync("/api/payments/iyzico/callback", cbContent);
        Assert.Equal(HttpStatusCode.Redirect, cbRes.StatusCode);
        Assert.Contains("status=success", cbRes.Headers.Location?.ToString());

        var sent = emailSender.SentEmails;
        Assert.Equal(2, sent.Count);
        Assert.Contains(sent, m => m.ToEmail == customerEmail && m.Subject.StartsWith("Siparişiniz alındı: ES-", StringComparison.Ordinal));
        Assert.Contains(sent, m => m.ToEmail == "esra@example.test" && m.Subject.StartsWith("Yeni sipariş: ES-", StringComparison.Ordinal));
    }
}
