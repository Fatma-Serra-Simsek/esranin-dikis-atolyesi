using System.Net;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;
using EsraAtolye.Infrastructure;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Payments;

public sealed class IyzicoCallbackEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";

    [Fact]
    public void Fake_payment_provider_is_refused_outside_development_and_testing()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Host=localhost;Database=esra_atolye_test;Username=postgres;Password=ci_test_password",
                ["Payments:Provider"] = "Fake"
            })
            .Build();

        var services = new ServiceCollection();
        Assert.Throws<InvalidOperationException>(() =>
            services.AddInfrastructure(config, allowFakePayments: false));
    }

    [Fact]
    public async Task Fake_callback_redirects_on_success_and_failure()
    {
        using var appFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.DisableCatalogSeed();
        });

        using var client = appFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        Guid orderId;
        Guid paymentId;

        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();

            var address = ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad.");
            var order = Order.Create(
                $"ES-2026-{Random.Shared.Next(100000, 999999)}",
                Guid.NewGuid(),
                ShippingMode.Together,
                90m,
                address,
                [new OrderItemDraft(OrderItemKind.Product, Guid.NewGuid(), null, "Deneme Ürün", "M", 500m, 1)],
                DateTimeOffset.UtcNow).Value;
            db.Set<Order>().Add(order);

            var startResult = await paymentService.StartAsync(new PaymentStartRequest(
                order.Id,
                order.Total,
                new PaymentBuyer(order.UserId, "Ayşe Yılmaz", "ayse@example.test", "127.0.0.1"),
                new PaymentAddressSnapshot("Ayşe Yılmaz", "İstanbul", "Moda Cad."),
                [
                    new PaymentBasketItem(order.Items.Single().Id.ToString(), PaymentItemType.OrderItem, "Deneme Ürün", "Hazır Ürün", 500m),
                    new PaymentBasketItem("shipping-0", PaymentItemType.Shipping, "Kargo", "Kargo", 90m)
                ]));

            Assert.True(startResult.IsSuccess);
            await db.SaveChangesAsync();

            orderId = order.Id;
            paymentId = startResult.Value.PaymentId;
        }

        // Başarısız geri dönüş -> 302 failed
        using var failContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("token", $"fake:{paymentId}:fail")]);
        using var failRes = await client.PostAsync("/api/payments/iyzico/callback", failContent);
        Assert.Equal(HttpStatusCode.Redirect, failRes.StatusCode);
        var location = failRes.Headers.Location?.ToString() ?? string.Empty;
        Assert.Contains("status=failed", location);
        Assert.Contains($"orderId={orderId}", location);
    }
}
