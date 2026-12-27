using System.Net;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Tailoring;

/// <summary>g7-01: teklif talepleri listesi, panel ayrıntısı ve teklif verme.</summary>
public sealed class WorkshopQuoteEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static async Task<List<Guid>> ListAllIdsAsync(G7TestHost h, string token, string query)
    {
        var ids = new List<Guid>();
        for (var page = 1; ; page++)
        {
            using var doc = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/quote-requests?{query}&page={page}&pageSize=48", token);
            var items = doc.RootElement.GetProperty("items").EnumerateArray().ToArray();
            ids.AddRange(items.Select(i => i.GetProperty("id").GetGuid()));
            if (ids.Count >= doc.RootElement.GetProperty("totalCount").GetInt32() || items.Length == 0)
            {
                return ids;
            }
        }
    }

    [Fact]
    public async Task Awaiting_quote_list_shows_oldest_first_other_filters_newest_first_and_accepts_multiple_statuses()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var fabric = await h.CreateFabricAsync();
        var first = await h.CreateCustomOrderAsync(customer, fabric);
        var second = await h.CreateCustomOrderAsync(customer, fabric);

        var awaiting = await ListAllIdsAsync(h, staff, "status=AwaitingQuote");
        Assert.True(awaiting.IndexOf(first) < awaiting.IndexOf(second), "Bekleyen talepler en eski üstte olmalı.");

        await h.QuoteAsync(staff, second);
        var both = await ListAllIdsAsync(h, staff, "status=AwaitingQuote&status=Quoted");
        Assert.Contains(first, both);
        Assert.Contains(second, both);
        Assert.True(both.IndexOf(second) < both.IndexOf(first), "Birden çok durumda en yeni üstte olmalı.");

        using var row = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, "/api/workshop/quote-requests?status=Quoted&pageSize=48", staff);
        var item = row.RootElement.GetProperty("items").EnumerateArray().First(i => i.GetProperty("id").GetGuid() == second);
        Assert.Equal(
            ["id", "orderNo", "status", "templateName", "fabricName", "latestQuotePrice", "createdAt", "customerName", "trackingNo"],
            item.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal("Test Müşterisi", item.GetProperty("customerName").GetString());
        Assert.Equal(2000m, item.GetProperty("latestQuotePrice").GetDecimal());
    }

    [Fact]
    public async Task Quote_moves_order_to_Quoted_with_three_day_validity_and_history_and_can_be_renewed()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (userId, customer, email) = await h.RegisterCustomerAsync();
        var id = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());

        var before = DateTimeOffset.UtcNow;
        using (var quote = await h.ExpectAsync(HttpStatusCode.Created, HttpMethod.Post, $"/api/workshop/custom-orders/{id}/quote", staff,
                   new { price = 2150.5m, deliveryDays = 14, note = "Astar dahil." }))
        {
            Assert.Equal(["id", "price", "deliveryDays", "note", "validUntil", "createdAt"], quote.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
            var validUntil = quote.RootElement.GetProperty("validUntil").GetDateTimeOffset();
            Assert.InRange(validUntil, before.AddDays(3).AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(3).AddMinutes(1));
        }

        // Teklif yenileme: Quoted iken yeni teklif verilebilir, en son teklif geçerlidir.
        await h.QuoteAsync(staff, id, price: 1900m);

        using var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/custom-orders/{id}", staff);
        var root = detail.RootElement;
        Assert.Equal("Quoted", root.GetProperty("status").GetString());
        Assert.Equal(2, root.GetProperty("quotes").GetArrayLength());
        Assert.Equal(
            ["AwaitingQuote", "Quoted", "Quoted"],
            root.GetProperty("statusHistory").EnumerateArray().Select(x => x.GetProperty("toStatus").GetString()!).ToArray());
        var customerJson = root.GetProperty("customer");
        Assert.Equal(userId, customerJson.GetProperty("id").GetGuid());
        Assert.Equal(email, customerJson.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("shippingAddress").ValueKind);
    }

    [Theory]
    [InlineData(0, 14, "price")]
    [InlineData(1000000.01, 14, "price")]
    [InlineData(100.123, 14, "price")]
    [InlineData(100, 0, "deliveryDays")]
    [InlineData(100, 121, "deliveryDays")]
    public async Task Invalid_price_or_delivery_days_returns_400_with_turkish_errors(double price, int days, string field)
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());

        using var problem = await h.ExpectAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/workshop/custom-orders/{id}/quote", staff,
            new { price = (decimal)price, deliveryDays = days });
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Quote_on_paid_order_returns_409_and_unknown_order_404()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff);
        await h.CheckoutAndPayAsync(customer);
        Assert.Equal("Paid", await h.CustomOrderStatusAsync(staff, id));

        using var conflict = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/workshop/custom-orders/{id}/quote", staff,
            new { price = 100m, deliveryDays = 5 });
        Assert.Equal("Tailoring.InvalidStatusTransition", G7TestHost.ErrorCode(conflict));

        using var missing = await h.ExpectAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/api/workshop/custom-orders/{Guid.NewGuid()}", staff);
        Assert.Equal("Tailoring.CustomOrderNotFound", G7TestHost.ErrorCode(missing));
    }

    [Fact]
    public async Task Workshop_quote_endpoints_return_403_for_customer_and_401_without_token()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var admin = await h.CreateStaffTokenAsync(Roles.Admin);
        var id = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());

        foreach (var (method, url) in new[]
                 {
                     (HttpMethod.Get, "/api/workshop/quote-requests"),
                     (HttpMethod.Get, $"/api/workshop/custom-orders/{id}"),
                     (HttpMethod.Post, $"/api/workshop/custom-orders/{id}/quote"),
                     (HttpMethod.Post, $"/api/workshop/custom-orders/{id}/status")
                 })
        {
            var (forbidden, _) = await h.SendAsync(method, url, customer, new { price = 100m, deliveryDays = 5, status = "Cutting" });
            Assert.Equal(HttpStatusCode.Forbidden, forbidden);
            var (unauthorized, _) = await h.SendAsync(method, url, null, new { price = 100m, deliveryDays = 5, status = "Cutting" });
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized);
        }

        // Admin de Esra panelini kullanır (WorkshopOnly).
        await h.QuoteAsync(admin, id);
    }
}
