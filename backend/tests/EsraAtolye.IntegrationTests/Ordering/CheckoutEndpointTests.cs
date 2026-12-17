using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Ordering;

public sealed class CheckoutEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";

    private WebApplicationFactory<Program> CreateFactory(OrderPaidCollector? collector = null) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.UseSetting("Notifications:WorkshopEmail", "esra@example.test");
            builder.DisableCatalogSeed();

            if (collector is not null)
            {
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton<IDomainEventHandler<OrderPaid>>(collector);
                });
            }
        });

    private static async Task EnsureDatabaseReadyAsync(WebApplicationFactory<Program> appFactory)
    {
        await using var scope = appFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await IdentitySeeder.SeedAsync(appFactory.Services);
    }

    private static async Task<(Guid UserId, string Token)> RegisterUserAsync(HttpClient client)
    {
        var email = $"checkout-{Guid.NewGuid():N}@example.com";
        using var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Checkout Müşterisi"
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return (
            doc.RootElement.GetProperty("user").GetProperty("id").GetGuid(),
            doc.RootElement.GetProperty("accessToken").GetString()!);
    }

    private static async Task<Guid> CreateAddressAsync(HttpClient client, string token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/addresses")
        {
            Content = JsonContent.Create(new
            {
                title = "Ev",
                fullName = "Ayşe Yılmaz",
                phone = "+90 555 111 22 33",
                city = "İstanbul",
                district = "Kadıköy",
                addressLine = "Moda Cad. No:10",
                isDefault = true
            })
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> SeedVariantAsync(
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

        return variant.Id;
    }

    [Fact]
    public async Task Checkout_and_successful_callback_decreases_stock_clears_cart_marks_paid_and_publishes_OrderPaid()
    {
        var collector = new OrderPaidCollector();
        using var appFactory = CreateFactory(collector);
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var (_, token) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var variantId = await SeedVariantAsync(appFactory, price: 600m, stock: 5);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using (var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 2 }))
        {
            Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        }

        using var checkoutRes = await client.PostAsJsonAsync("/api/checkout", new { addressId });
        Assert.Equal(HttpStatusCode.Created, checkoutRes.StatusCode);

        Guid orderId;
        Guid paymentId;
        using (var doc = JsonDocument.Parse(await checkoutRes.Content.ReadAsStringAsync()))
        {
            orderId = doc.RootElement.GetProperty("orderId").GetGuid();
            paymentId = doc.RootElement.GetProperty("paymentId").GetGuid();
            Assert.Equal(1290m, doc.RootElement.GetProperty("amount").GetDecimal());
            Assert.Contains("fake:", doc.RootElement.GetProperty("checkoutFormContent").GetString()!);
        }

        using var cbContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{paymentId}:success")]);
        using var cbRes = await client.PostAsync("/api/payments/iyzico/callback", cbContent);
        Assert.Equal(HttpStatusCode.Redirect, cbRes.StatusCode);
        Assert.Contains($"status=success&orderId={orderId}", cbRes.Headers.Location?.ToString());

        // Stok düştü, sipariş Paid oldu
        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var variant = await db.Set<ProductVariant>().SingleAsync(v => v.Id == variantId);
            Assert.Equal(3, variant.StockQuantity);

            var order = await db.Set<Order>().SingleAsync(o => o.Id == orderId);
            Assert.Equal(OrderStatus.Paid, order.Status);
            Assert.NotNull(order.PaidAt);

            var payment = await db.Set<Payment>().SingleAsync(p => p.Id == paymentId);
            Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        }

        // Sepet boşaldı
        using var cartRes = await client.GetAsync("/api/cart");
        using (var doc = JsonDocument.Parse(await cartRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("itemCount").GetInt32());
        }

        // OrderPaid olayı yayımlandı
        Assert.Contains(collector.Events, e => e.OrderId == orderId && e.Total == 1290m);
    }

    [Fact]
    public async Task Failed_callback_keeps_cart_and_pending_order_and_retry_cancels_previous_order()
    {
        using var appFactory = CreateFactory();
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var (_, token) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var variantId = await SeedVariantAsync(appFactory, price: 500m, stock: 4);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using (var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 1 }))
        {
            Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        }

        // 1. Checkout + başarısız ödeme
        using var checkout1 = await client.PostAsJsonAsync("/api/checkout", new { addressId });
        Assert.Equal(HttpStatusCode.Created, checkout1.StatusCode);
        Guid firstOrderId;
        Guid firstPaymentId;
        using (var doc = JsonDocument.Parse(await checkout1.Content.ReadAsStringAsync()))
        {
            firstOrderId = doc.RootElement.GetProperty("orderId").GetGuid();
            firstPaymentId = doc.RootElement.GetProperty("paymentId").GetGuid();
        }

        using var failContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{firstPaymentId}:fail")]);
        using var failRes = await client.PostAsync("/api/payments/iyzico/callback", failContent);
        Assert.Equal(HttpStatusCode.Redirect, failRes.StatusCode);
        Assert.Contains("status=failed", failRes.Headers.Location?.ToString());

        // Sepet hâlâ dolu
        using var cartRes = await client.GetAsync("/api/cart");
        using (var doc = JsonDocument.Parse(await cartRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("itemCount").GetInt32());
        }

        // 2. Yeniden checkout -> ilk PendingPayment sipariş Cancelled olur
        using var checkout2 = await client.PostAsJsonAsync("/api/checkout", new { addressId });
        Assert.Equal(HttpStatusCode.Created, checkout2.StatusCode);

        using var scope = appFactory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var firstOrder = await db.Set<Order>().SingleAsync(o => o.Id == firstOrderId);
        Assert.Equal(OrderStatus.Cancelled, firstOrder.Status);
    }

    [Fact]
    public async Task Checkout_rejects_empty_cart_with_409_and_other_users_address_with_404()
    {
        using var appFactory = CreateFactory();
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        var (_, user1Token) = await RegisterUserAsync(client);
        var (_, user2Token) = await RegisterUserAsync(client);
        var user1AddressId = await CreateAddressAsync(client, user1Token);
        var variantId = await SeedVariantAsync(appFactory, price: 400m, stock: 5);

        // Boş sepet -> 409
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user1Token);
        using var emptyRes = await client.PostAsJsonAsync("/api/checkout", new { addressId = user1AddressId });
        Assert.Equal(HttpStatusCode.Conflict, emptyRes.StatusCode);

        // Başkasının adresi -> 404
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user2Token);
        using (var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 1 }))
        {
            Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        }

        using var wrongAddrRes = await client.PostAsJsonAsync("/api/checkout", new { addressId = user1AddressId });
        Assert.Equal(HttpStatusCode.NotFound, wrongAddrRes.StatusCode);
    }

    [Fact]
    public async Task Successful_callback_when_stock_depleted_refunds_payment_and_never_makes_stock_negative()
    {
        using var appFactory = CreateFactory();
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var (_, token) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var variantId = await SeedVariantAsync(appFactory, price: 700m, stock: 2);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using (var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 2 }))
        {
            Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        }

        using var checkoutRes = await client.PostAsJsonAsync("/api/checkout", new { addressId });
        Assert.Equal(HttpStatusCode.Created, checkoutRes.StatusCode);
        Guid orderId;
        Guid paymentId;
        using (var doc = JsonDocument.Parse(await checkoutRes.Content.ReadAsStringAsync()))
        {
            orderId = doc.RootElement.GetProperty("orderId").GetGuid();
            paymentId = doc.RootElement.GetProperty("paymentId").GetGuid();
        }

        // Ödeme sırasında başka biri stoğu 1'e düşürdü
        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var variant = await db.Set<ProductVariant>().SingleAsync(v => v.Id == variantId);
            Assert.True(variant.DecreaseStock(1).IsSuccess);
            await db.SaveChangesAsync();
        }

        using var cbContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{paymentId}:success")]);
        using var cbRes = await client.PostAsync("/api/payments/iyzico/callback", cbContent);
        Assert.Equal(HttpStatusCode.Redirect, cbRes.StatusCode);
        Assert.Contains("reason=out-of-stock-refunded", cbRes.Headers.Location?.ToString());

        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var variant = await db.Set<ProductVariant>().SingleAsync(v => v.Id == variantId);
            Assert.Equal(1, variant.StockQuantity);

            var order = await db.Set<Order>().SingleAsync(o => o.Id == orderId);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.NotNull(order.PaidAt);

            var payment = await db.Set<Payment>().SingleAsync(p => p.Id == paymentId);
            Assert.Equal(PaymentStatus.Refunded, payment.Status);
        }
    }

    private sealed class OrderPaidCollector : IDomainEventHandler<OrderPaid>
    {
        public List<OrderPaid> Events { get; } = [];

        public Task Handle(OrderPaid domainEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(domainEvent);
            return Task.CompletedTask;
        }
    }
}
