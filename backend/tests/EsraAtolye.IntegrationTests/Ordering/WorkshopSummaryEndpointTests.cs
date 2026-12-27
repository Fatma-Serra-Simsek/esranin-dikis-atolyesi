using System.Net;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Ordering;

/// <summary>
/// g7-11: panel özeti. Veritabanı testler arasında paylaşıldığı için sayılar mutlak değil, testin oluşturduğu kayıtların
/// özete eklediği farkla doğrulanır (testler sırayla çalışır).
/// </summary>
public sealed class WorkshopSummaryEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/workshop/summary";

    private sealed record Summary(int PendingQuote, int OrdersToPrepare, int LowStockProduct, int LowStockFabric);

    private static async Task<Summary> ReadAsync(G7TestHost h, string staff)
    {
        using var doc = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, Url, staff);
        var root = doc.RootElement;
        Assert.Equal(
            ["pendingQuoteCount", "ordersToPrepareCount", "lowStockProductCount", "lowStockFabricCount"],
            root.EnumerateObject().Select(p => p.Name).ToArray());
        return new Summary(
            root.GetProperty("pendingQuoteCount").GetInt32(),
            root.GetProperty("ordersToPrepareCount").GetInt32(),
            root.GetProperty("lowStockProductCount").GetInt32(),
            root.GetProperty("lowStockFabricCount").GetInt32());
    }

    private static async Task SeedProductAsync(G7TestHost h, bool isActive, params int[] stocks)
    {
        await using var scope = h.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = Category.Create($"Özet {suffix}", $"ozet-{suffix}", 1, true).Value;
        var product = Product.Create(category.Id, $"Özet Elbise {suffix}", $"ozet-elbise-{suffix}", null, 500m, null,
            DateTimeOffset.UtcNow, isActive).Value;
        string[] sizes = ["S", "M", "L", "XL"];
        for (var i = 0; i < stocks.Length; i++)
        {
            Assert.True(product.AddVariant(sizes[i], stocks[i]).IsSuccess);
        }

        db.Set<Category>().Add(category);
        db.Set<Product>().Add(product);
        await db.SaveChangesAsync();
    }

    private static async Task SeedFabricAsync(G7TestHost h, decimal stockMeters, bool isActive)
    {
        await using var scope = h.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var fabric = Fabric.Create($"Özet Keten {suffix}", "Keten", "Bej", "%100 keten",
            StretchLevel.None, ThicknessLevel.Medium, null, 250m, stockMeters, isActive).Value;
        db.Set<Fabric>().Add(fabric);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Each_counter_counts_only_what_the_contract_says()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var before = await ReadAsync(h, staff);

        // Düşük stok: aktif üründe herhangi bir beden ≤ 1 sayılır; pasif ürün ve bütün bedenleri 2+ olan ürün sayılmaz.
        await SeedProductAsync(h, isActive: true, 5, 1);
        await SeedProductAsync(h, isActive: true, 0, 0);
        await SeedProductAsync(h, isActive: true, 2, 3);
        await SeedProductAsync(h, isActive: false, 0);

        // Kumaş: aktif ve ≤ 3 metre sayılır.
        await SeedFabricAsync(h, 3m, isActive: true);
        await SeedFabricAsync(h, 3.5m, isActive: true);
        await SeedFabricAsync(h, 0m, isActive: false);

        // Bekleyen teklif: AwaitingQuote. Teklif verilen (Quoted) sayılmaz.
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var fabricId = await h.CreateFabricAsync();
        await h.CreateCustomOrderAsync(customer, fabricId);
        var quoted = await h.CreateCustomOrderAsync(customer, fabricId);
        await h.QuoteAsync(staff, quoted);

        var mid = await ReadAsync(h, staff);
        Assert.Equal(before.PendingQuote + 1, mid.PendingQuote);
        Assert.Equal(before.LowStockProduct + 2, mid.LowStockProduct);
        Assert.Equal(before.LowStockFabric + 1, mid.LowStockFabric);
        Assert.Equal(before.OrdersToPrepare, mid.OrdersToPrepare);

        // Hazırlanacak: hazır ürün içeren Paid sipariş (+1) ve aynı siparişteki Paid özel sipariş (+1) = +2.
        var (_, variantId) = await h.SeedVariantAsync(price: 400m, stock: 10);
        var customOrderId = await h.ApprovedCustomOrderInCartAsync(customer, staff);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var (orderId, _) = await h.CheckoutAndPayAsync(customer, "Separate");

        var paid = await ReadAsync(h, staff);
        Assert.Equal(mid.OrdersToPrepare + 2, paid.OrdersToPrepare);

        // Preparing ve Cutting/Sewing hâlâ hazırlanacak; Shipped olunca düşer.
        using (await h.SetOrderStatusAsync(staff, orderId, "Preparing")) { }
        using (await h.SetCustomOrderStatusAsync(staff, customOrderId, "Cutting")) { }
        using (await h.SetCustomOrderStatusAsync(staff, customOrderId, "Sewing")) { }
        Assert.Equal(paid.OrdersToPrepare, (await ReadAsync(h, staff)).OrdersToPrepare);

        using (await h.SetOrderStatusAsync(staff, orderId, "Shipped", "TR123456789")) { }
        Assert.Equal(paid.OrdersToPrepare - 1, (await ReadAsync(h, staff)).OrdersToPrepare);

        using (await h.SetCustomOrderStatusAsync(staff, customOrderId, "Shipped", "TR987654321")) { }
        Assert.Equal(mid.OrdersToPrepare, (await ReadAsync(h, staff)).OrdersToPrepare);
    }

    [Fact]
    public async Task Only_custom_order_purchase_counts_once()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var before = await ReadAsync(h, staff);

        // Yalnızca özel dikim içeren sipariş hazır ürün sayısına girmez; yalnızca özel sipariş olarak bir kez sayılır.
        await h.ApprovedCustomOrderInCartAsync(customer, staff);
        await h.CheckoutAndPayAsync(customer);

        Assert.Equal(before.OrdersToPrepare + 1, (await ReadAsync(h, staff)).OrdersToPrepare);
    }

    [Theory]
    [InlineData(Roles.Workshop, HttpStatusCode.OK)]
    [InlineData(Roles.Admin, HttpStatusCode.OK)]
    public async Task Workshop_and_admin_can_read_summary(string role, HttpStatusCode expected)
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var token = await h.CreateStaffTokenAsync(role);
        var (status, body) = await h.SendAsync(HttpMethod.Get, Url, token);
        using (body)
        {
            Assert.Equal(expected, status);
        }
    }

    [Fact]
    public async Task Customer_gets_403_and_anonymous_gets_401()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var (_, customer, _) = await h.RegisterCustomerAsync();

        var (customerStatus, customerBody) = await h.SendAsync(HttpMethod.Get, Url, customer);
        customerBody.Dispose();
        Assert.Equal(HttpStatusCode.Forbidden, customerStatus);

        var (anonStatus, anonBody) = await h.SendAsync(HttpMethod.Get, Url, null);
        anonBody.Dispose();
        Assert.Equal(HttpStatusCode.Unauthorized, anonStatus);
    }
}
