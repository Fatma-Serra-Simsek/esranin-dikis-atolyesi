using System.Net;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Ordering;

/// <summary>g7-03: hazır ürün ve özel sipariş durumları, Together kargosu, iptal ve kısmi iade.</summary>
public sealed class WorkshopOrderStatusTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static async Task<(G7TestHost Host, string Staff, string Customer, Guid OrderId, Guid PaymentId, Guid VariantId)> ProductOrderAsync(
        WebApplicationFactory<Program> factory, decimal price = 600m, int quantity = 2)
    {
        var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price, stock: 5);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, quantity);
        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer);
        return (h, staff, customer, orderId, paymentId, variantId);
    }

    [Fact]
    public async Task Product_order_moves_Paid_Preparing_Shipped_Delivered_and_rejects_skips()
    {
        var (h, staff, _, orderId, _, _) = await ProductOrderAsync(factory);
        await using var _h = h;

        using (var skip = await h.SetOrderStatusAsync(staff, orderId, "Shipped", "YK123456789TR", HttpStatusCode.Conflict))
        {
            Assert.Equal("Ordering.InvalidStatusTransition", G7TestHost.ErrorCode(skip));
        }

        using (var preparing = await h.SetOrderStatusAsync(staff, orderId, "Preparing"))
        {
            Assert.Equal("Preparing", preparing.RootElement.GetProperty("status").GetString());
        }

        using (var noTracking = await h.SetOrderStatusAsync(staff, orderId, "Shipped", null, HttpStatusCode.BadRequest))
        {
            Assert.True(noTracking.RootElement.GetProperty("errors").TryGetProperty("trackingNo", out _));
        }

        using (var shipped = await h.SetOrderStatusAsync(staff, orderId, "Shipped", "YK123456789TR"))
        {
            Assert.Equal("YK123456789TR", shipped.RootElement.GetProperty("trackingNo").GetString());
        }

        using (var delivered = await h.SetOrderStatusAsync(staff, orderId, "Delivered"))
        {
            Assert.Equal("Delivered", delivered.RootElement.GetProperty("status").GetString());
        }

        using var cancel = await h.SetOrderStatusAsync(staff, orderId, "Cancelled", null, HttpStatusCode.Conflict);
        Assert.Equal("Ordering.InvalidStatusTransition", G7TestHost.ErrorCode(cancel));
    }

    [Fact]
    public async Task Workshop_order_list_and_detail_show_customer_shipping_mode_and_items()
    {
        var (h, staff, _, orderId, _, _) = await ProductOrderAsync(factory);
        await using var _h = h;

        using var list = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, "/api/workshop/orders?status=Paid&pageSize=48", staff);
        var row = list.RootElement.GetProperty("items").EnumerateArray().First(i => i.GetProperty("id").GetGuid() == orderId);
        Assert.Equal("Test Müşterisi", row.GetProperty("customerName").GetString());
        Assert.Equal("Together", row.GetProperty("shippingMode").GetString());
        Assert.False(row.GetProperty("waitingForCustomOrder").GetBoolean());

        using var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff);
        var root = detail.RootElement;
        Assert.Equal("Moda Cad. No:10", root.GetProperty("shippingAddress").GetProperty("addressLine").GetString());
        Assert.Equal("Test Müşterisi", root.GetProperty("customer").GetProperty("fullName").GetString());
        // Kullanıcıda telefon yoksa teslimat adresindeki telefon gösterilir.
        Assert.Equal("+90 555 111 22 33", root.GetProperty("customer").GetProperty("phone").GetString());
        Assert.Single(root.GetProperty("items").EnumerateArray());

        var (missing, _) = await h.SendAsync(HttpMethod.Get, $"/api/workshop/orders/{Guid.NewGuid()}", staff);
        Assert.Equal(HttpStatusCode.NotFound, missing);
    }

    [Fact]
    public async Task Cancelling_products_refunds_items_and_shipping_and_restores_stock()
    {
        var (h, staff, _, orderId, paymentId, variantId) = await ProductOrderAsync(factory, price: 300m, quantity: 2);
        await using var _h = h;
        Assert.Equal(3, await h.StockOfAsync(variantId));

        using var cancelled = await h.SetOrderStatusAsync(staff, orderId, "Cancelled");

        Assert.Equal("Cancelled", cancelled.RootElement.GetProperty("status").GetString());
        Assert.Equal(5, await h.StockOfAsync(variantId));
        var items = await h.PaymentItemsAsync(paymentId);
        Assert.All(items, i => Assert.True(i.Refunded));
        Assert.Contains(items, i => i.Type == "Shipping" && i.Amount == 90m);
        Assert.Equal("Refunded", await h.PaymentStatusAsync(paymentId));
    }

    [Fact]
    public async Task Failed_refund_leaves_order_unchanged_and_returns_409()
    {
        var (h, staff, _, orderId, _, variantId) = await ProductOrderAsync(factory);
        await using var _h = h;
        h.Gateway.FailRefunds = true;
        try
        {
            using var problem = await h.SetOrderStatusAsync(staff, orderId, "Cancelled", null, HttpStatusCode.Conflict);
            Assert.Equal("Payments.RefundFailed", G7TestHost.ErrorCode(problem));
        }
        finally
        {
            h.Gateway.FailRefunds = false;
        }

        using var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff);
        Assert.Equal("Paid", detail.RootElement.GetProperty("status").GetString());
        Assert.Equal(3, await h.StockOfAsync(variantId));
    }

    [Fact]
    public async Task Custom_order_moves_Paid_Cutting_Sewing_Shipped_Completed_and_cannot_be_cancelled_after_Cutting()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff);
        await h.CheckoutAndPayAsync(customer);

        using (await h.SetCustomOrderStatusAsync(staff, id, "Cutting")) { }
        using (var cancel = await h.SetCustomOrderStatusAsync(staff, id, "Cancelled", null, HttpStatusCode.Conflict))
        {
            Assert.Equal("Tailoring.InvalidStatusTransition", G7TestHost.ErrorCode(cancel));
        }

        using (var skip = await h.SetCustomOrderStatusAsync(staff, id, "Completed", null, HttpStatusCode.Conflict)) { }
        using (await h.SetCustomOrderStatusAsync(staff, id, "Sewing")) { }
        using (var noTracking = await h.SetCustomOrderStatusAsync(staff, id, "Shipped", " ", HttpStatusCode.BadRequest))
        {
            Assert.True(noTracking.RootElement.GetProperty("errors").TryGetProperty("trackingNo", out _));
        }

        using (var shipped = await h.SetCustomOrderStatusAsync(staff, id, "Shipped", "YK999"))
        {
            Assert.Equal("YK999", shipped.RootElement.GetProperty("trackingNo").GetString());
            Assert.True(shipped.RootElement.TryGetProperty("customer", out _));
        }

        using var completed = await h.SetCustomOrderStatusAsync(staff, id, "Completed");
        Assert.Equal(
            ["AwaitingQuote", "Quoted", "Approved", "Paid", "Cutting", "Sewing", "Shipped", "Completed"],
            completed.RootElement.GetProperty("statusHistory").EnumerateArray().Select(x => x.GetProperty("toStatus").GetString()!).ToArray());
    }

    [Fact]
    public async Task Together_order_waits_for_custom_order_and_ships_with_same_tracking_number()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff);
        var (orderId, _) = await h.CheckoutAndPayAsync(customer, "Together");

        using (await h.SetOrderStatusAsync(staff, orderId, "Preparing")) { }
        using (var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff))
        {
            Assert.True(detail.RootElement.GetProperty("waitingForCustomOrder").GetBoolean());
        }

        using (var waiting = await h.SetOrderStatusAsync(staff, orderId, "Shipped", "YK111", HttpStatusCode.Conflict))
        {
            Assert.Equal("Ordering.WaitingForCustomOrder", G7TestHost.ErrorCode(waiting));
        }

        using (await h.SetCustomOrderStatusAsync(staff, id, "Cutting")) { }
        using (await h.SetCustomOrderStatusAsync(staff, id, "Sewing")) { }
        using (await h.SetCustomOrderStatusAsync(staff, id, "Shipped", "YK222")) { }

        using var shipped = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff);
        Assert.Equal("Shipped", shipped.RootElement.GetProperty("status").GetString());
        Assert.Equal("YK222", shipped.RootElement.GetProperty("trackingNo").GetString());
    }

    [Fact]
    public async Task Cancelling_paid_custom_order_refunds_only_its_item_and_its_separate_shipment()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff, price: 1000m);
        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer, "Separate");

        using var cancelled = await h.SetCustomOrderStatusAsync(staff, id, "Cancelled");
        Assert.Equal("Cancelled", cancelled.RootElement.GetProperty("status").GetString());

        var items = await h.PaymentItemsAsync(paymentId);
        // Hazır ürün (600) ve gönderimi kalır; özel dikim (1000) ve kendi kargosu (shipping-1, 90) iade edilir.
        Assert.Equal([90m, 1000m], items.Where(i => i.Refunded).Select(i => i.Amount).OrderBy(x => x).ToArray());
        Assert.Contains(items, i => i.ItemRef == "shipping-1" && i.Refunded);
        Assert.Contains(items, i => i.ItemRef == "shipping-0" && !i.Refunded);

        using var order = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/workshop/orders/{orderId}", staff);
        Assert.Equal("Paid", order.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Workshop_order_endpoints_return_403_for_customer_and_401_without_token()
    {
        var (h, _, customer, orderId, _, _) = await ProductOrderAsync(factory);
        await using var _h = h;

        foreach (var (method, url) in new[]
                 {
                     (HttpMethod.Get, "/api/workshop/orders"),
                     (HttpMethod.Get, $"/api/workshop/orders/{orderId}"),
                     (HttpMethod.Post, $"/api/workshop/orders/{orderId}/status")
                 })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await h.SendAsync(method, url, customer, new { status = "Preparing" })).Status);
            Assert.Equal(HttpStatusCode.Unauthorized, (await h.SendAsync(method, url, null, new { status = "Preparing" })).Status);
        }
    }
}
