using System.Net;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Tailoring;

/// <summary>
/// g7-16: G7'nin uçtan uca kuralları (Testing ortamı, Fake ödeme sağlayıcısı, bellekteki e-posta gönderici; kullanıcılar
/// test içinde oluşturulur). Diğer G7 test sınıflarının kapsamadığı birleşik akışlar burada.
/// </summary>
public sealed class G7AcceptanceTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static string[] History(JsonDocument detail) =>
        detail.RootElement.GetProperty("statusHistory").EnumerateArray()
            .Select(h => h.GetProperty("toStatus").GetString()!)
            .ToArray();

    private static string[] Subjects(G7TestHost h, string to) =>
        h.Emails.SentEmails.Where(e => e.ToEmail == to).Select(e => e.Subject).ToArray();

    [Fact]
    public async Task Custom_order_end_to_end_records_history_and_sends_the_expected_email_at_each_step()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, email) = await h.RegisterCustomerAsync();
        h.Emails.Clear();

        var id = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());
        Assert.Collection(Subjects(h, G7TestHost.WorkshopEmail), s => Assert.StartsWith("Yeni teklif talebi: OZ-", s));

        await h.QuoteAsync(staff, id, price: 1800m);
        Assert.Collection(Subjects(h, email), s => Assert.StartsWith("Teklifiniz hazır: OZ-", s));

        h.Emails.Clear();
        await h.ApproveAsync(customer, id);
        Assert.Empty(h.Emails.SentEmails); // Approved için e-posta yok.

        await h.AddCustomOrderToCartAsync(customer, id);
        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer);
        Assert.Equal("Succeeded", await h.PaymentStatusAsync(paymentId));
        Assert.Contains(Subjects(h, G7TestHost.WorkshopEmail), s => s.StartsWith("Özel sipariş ödendi: OZ-", StringComparison.Ordinal));
        Assert.Contains(Subjects(h, email), s => s.StartsWith("Siparişiniz alındı: ES-", StringComparison.Ordinal));

        var steps = new (string Status, string? TrackingNo, string? CustomerSubject)[]
        {
            ("Cutting", null, "Siparişiniz hazırlanıyor: OZ-"),
            ("Sewing", null, null),
            ("Shipped", "TR555666777", "Siparişiniz kargoda: OZ-"),
            ("Completed", null, "Siparişiniz tamamlandı: OZ-")
        };
        foreach (var (status, trackingNo, subject) in steps)
        {
            h.Emails.Clear();
            using var detail = await h.SetCustomOrderStatusAsync(staff, id, status, trackingNo);
            Assert.Equal(status, detail.RootElement.GetProperty("status").GetString());
            Assert.Equal(status, History(detail)[^1]);
            if (subject is null)
            {
                Assert.Empty(h.Emails.SentEmails);
            }
            else
            {
                Assert.Collection(Subjects(h, email), s => Assert.StartsWith(subject, s));
            }
        }

        using var final = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/custom-orders/{id}", customer);
        Assert.Equal(
            ["AwaitingQuote", "Quoted", "Approved", "Paid", "Cutting", "Sewing", "Shipped", "Completed"],
            History(final));
        Assert.Equal("TR555666777", final.RootElement.GetProperty("trackingNo").GetString());
        Assert.Equal(orderId, final.RootElement.GetProperty("paidOrder").GetProperty("id").GetGuid());
    }

    public static TheoryData<string, decimal, decimal, string[]> ShippingCases() => new()
    {
        // Kargo 90 TL, eşik 1.500 TL (varsayılan). Beklenen: ödemedeki kargo kalemleri "anahtar:tutar".
        { "Together", 600m, 2000m, [] },                               // 2.600 ≥ 1.500: tek gönderim, ücretsiz
        { "Together", 600m, 800m, ["shipping-0:90.00"] },              // 1.400 < 1.500: tek gönderim, tek ücret
        { "Separate", 600m, 2000m, ["shipping-0:90.00"] },             // hazır ürün 600 ücretli, özel dikim 2.000 ücretsiz
        { "Separate", 600m, 800m, ["shipping-0:90.00", "shipping-1:90.00"] }, // iki gönderim, iki ücret
        { "Separate", 1600m, 800m, ["shipping-1:90.00"] }              // eşik her gönderime ayrı bakar
    };

    [Theory]
    [MemberData(nameof(ShippingCases))]
    public async Task Payment_items_carry_one_shipping_item_per_paid_shipment(string mode, decimal productPrice, decimal quotePrice, string[] expected)
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        await h.ApprovedCustomOrderInCartAsync(customer, staff, quotePrice);
        var (_, variantId) = await h.SeedVariantAsync(price: productPrice);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);

        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer, mode);

        var items = await h.PaymentItemsAsync(paymentId);
        var shipping = items.Where(i => i.ItemRef.StartsWith("shipping-", StringComparison.Ordinal))
            .Select(i => $"{i.ItemRef}:{i.Amount:0.00}")
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expected, shipping);
        Assert.Equal(2, items.Count(i => !i.ItemRef.StartsWith("shipping-", StringComparison.Ordinal)));

        using var order = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/orders/{orderId}", customer);
        Assert.Equal(expected.Length * 90m, order.RootElement.GetProperty("shippingFee").GetDecimal());
        Assert.Equal(mode, order.RootElement.GetProperty("shippingMode").GetString());
    }

    [Fact]
    public async Task Together_shared_shipping_is_refunded_only_when_the_last_part_is_cancelled()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var customOrderId = await h.ApprovedCustomOrderInCartAsync(customer, staff, 800m);
        var (_, variantId) = await h.SeedVariantAsync(price: 600m, stock: 4);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer, "Together");

        using (await h.SetCustomOrderStatusAsync(staff, customOrderId, "Cancelled")) { }
        var afterCustom = await h.PaymentItemsAsync(paymentId);
        var refundedNow = Assert.Single(afterCustom, i => i.Refunded);
        Assert.Equal(800m, refundedNow.Amount); // yalnızca özel dikim kalemi
        Assert.False(afterCustom.Single(i => i.ItemRef == "shipping-0").Refunded);

        // Özel dikim iptal edildi: hazır ürün artık beklemez; iptal edilince ortak gönderimin kargosu da iade edilir.
        using (var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff))
        {
            Assert.False(detail.RootElement.GetProperty("waitingForCustomOrder").GetBoolean());
        }

        using (await h.SetOrderStatusAsync(staff, orderId, "Cancelled")) { }
        var afterAll = await h.PaymentItemsAsync(paymentId);
        Assert.All(afterAll, i => Assert.True(i.Refunded, i.ItemRef));
        Assert.Equal("Refunded", await h.PaymentStatusAsync(paymentId));
        Assert.Equal(4, await h.StockOfAsync(variantId));
    }

    public static TheoryData<string, string> PanelEndpoints() => new()
    {
        { "GET", "/api/workshop/summary" },
        { "GET", "/api/workshop/quote-requests" },
        { "GET", "/api/workshop/custom-orders/{custom}" },
        { "POST", "/api/workshop/custom-orders/{custom}/quote" },
        { "POST", "/api/workshop/custom-orders/{custom}/status" },
        { "GET", "/api/workshop/orders" },
        { "GET", "/api/workshop/orders/{order}" },
        { "POST", "/api/workshop/orders/{order}/status" },
        { "GET", "/api/workshop/shipping-settings" },
        { "PUT", "/api/workshop/shipping-settings" }
    };

    [Theory]
    [MemberData(nameof(PanelEndpoints))]
    public async Task Every_G7_panel_endpoint_is_403_for_customer_and_401_without_token(string method, string template)
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var url = template.Replace("{custom}", Guid.NewGuid().ToString()).Replace("{order}", Guid.NewGuid().ToString());
        object? body = method == "GET" ? null : new { };

        var (customerStatus, customerBody) = await h.SendAsync(new HttpMethod(method), url, customer, body);
        customerBody.Dispose();
        Assert.Equal(HttpStatusCode.Forbidden, customerStatus);

        var (anonStatus, anonBody) = await h.SendAsync(new HttpMethod(method), url, null, body);
        anonBody.Dispose();
        Assert.Equal(HttpStatusCode.Unauthorized, anonStatus);
    }
}
