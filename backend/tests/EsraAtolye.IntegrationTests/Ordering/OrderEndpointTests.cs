using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Ordering;

public sealed class OrderEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";

    private WebApplicationFactory<Program> CreateFactory() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.DisableCatalogSeed();
        });

    private static async Task<(Guid UserId, string Token)> RegisterUserAsync(HttpClient client)
    {
        var email = $"siparis-{Guid.NewGuid():N}@example.com";
        using var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Sipariş Kullanıcısı"
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return (
            doc.RootElement.GetProperty("user").GetProperty("id").GetGuid(),
            doc.RootElement.GetProperty("accessToken").GetString()!);
    }

    [Fact]
    public async Task OrderNumberGenerator_produces_sequential_ES_YYYY_NNNNNN_numbers_and_listOrders_filters_paid()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var (user1Id, user1Token) = await RegisterUserAsync(client);
        var (_, user2Token) = await RegisterUserAsync(client);

        Guid paidOrderId;
        Guid pendingOrderId;

        using (var scope = appFactory.Services.CreateScope())
        {
            var generator = scope.ServiceProvider.GetRequiredService<IOrderNumberGenerator>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var no1 = await generator.NextAsync();
            var no2 = await generator.NextAsync();
            Assert.Matches(new Regex(@"^ES-\d{4}-\d{6}$"), no1);
            Assert.Matches(new Regex(@"^ES-\d{4}-\d{6}$"), no2);
            Assert.NotEqual(no1, no2);

            var address = ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad.");
            var pending = Order.Create(
                no1,
                user1Id,
                ShippingMode.Together,
                90m,
                address,
                [new OrderItemDraft(OrderItemKind.Product, Guid.NewGuid(), null, "Bekleyen Ürün", "S", 400m, 1)],
                DateTimeOffset.UtcNow.AddMinutes(-5)).Value;

            var paid = Order.Create(
                no2,
                user1Id,
                ShippingMode.Together,
                0m,
                address,
                [new OrderItemDraft(OrderItemKind.Product, Guid.NewGuid(), null, "Ödenen Ürün", "M", 1600m, 1)],
                DateTimeOffset.UtcNow).Value;
            paid.MarkPaid(DateTimeOffset.UtcNow);
            paid.ClearDomainEvents();

            db.Set<Order>().AddRange(pending, paid);
            await db.SaveChangesAsync();

            pendingOrderId = pending.Id;
            paidOrderId = paid.Id;
        }

        // User 1 listOrders -> yalnızca PaidAt dolu sipariş
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user1Token);
        using var listRes = await client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        using (var doc = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("totalCount").GetInt32());
            Assert.Equal(paidOrderId, doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
        }

        // User 1 getOrder -> kendi pending siparişini de görebilir
        using var getPendingRes = await client.GetAsync($"/api/orders/{pendingOrderId}");
        Assert.Equal(HttpStatusCode.OK, getPendingRes.StatusCode);

        // User 2 getOrder -> başkasının siparişi 404
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user2Token);
        using var otherRes = await client.GetAsync($"/api/orders/{paidOrderId}");
        Assert.Equal(HttpStatusCode.NotFound, otherRes.StatusCode);
    }
}
