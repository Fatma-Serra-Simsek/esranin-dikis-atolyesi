using System.Net;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Tailoring;

/// <summary>g7-02: teklif onayı ve reddi, sepete ekleme, özel dikimin sepetten ödenmesi ve kalem iadesi.</summary>
public sealed class CustomOrderPurchaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Customer_approves_or_rejects_quote_and_cannot_decide_outside_Quoted()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var fabric = await h.CreateFabricAsync();

        var approved = await h.CreateCustomOrderAsync(customer, fabric);
        using (var early = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/custom-orders/{approved}/approve", customer))
        {
            Assert.Equal("Tailoring.InvalidStatusTransition", G7TestHost.ErrorCode(early));
        }

        await h.QuoteAsync(staff, approved);
        using (var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/custom-orders/{approved}/approve", customer))
        {
            Assert.Equal("Approved", detail.RootElement.GetProperty("status").GetString());
            Assert.Equal(
                ["id", "orderNo", "status", "design", "measurements", "shippingAddress", "trackingNo", "quotes", "statusHistory", "createdAt", "paidOrder"],
                detail.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        }

        using (var again = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/custom-orders/{approved}/reject", customer))
        {
            Assert.Equal("Tailoring.InvalidStatusTransition", G7TestHost.ErrorCode(again));
        }

        var rejected = await h.CreateCustomOrderAsync(customer, fabric);
        await h.QuoteAsync(staff, rejected);
        using var rejectedDetail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/custom-orders/{rejected}/reject", customer);
        Assert.Equal("Rejected", rejectedDetail.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Expired_quote_cannot_be_approved()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());
        await h.QuoteAsync(staff, id);
        await h.ExpireQuotesAsync(id);

        using var problem = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/custom-orders/{id}/approve", customer);
        Assert.Equal("Tailoring.QuoteExpired", G7TestHost.ErrorCode(problem));
        Assert.Equal("Teklifin süresi doldu; Esra'dan yeni teklif isteyin.", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Other_users_order_is_404_for_decisions_and_cart()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, owner, _) = await h.RegisterCustomerAsync();
        var (_, other, _) = await h.RegisterCustomerAsync();
        var id = await h.CreateCustomOrderAsync(owner, await h.CreateFabricAsync());
        await h.QuoteAsync(staff, id);

        foreach (var url in new[] { $"/api/custom-orders/{id}/approve", $"/api/custom-orders/{id}/reject" })
        {
            var (status, _) = await h.SendAsync(HttpMethod.Post, url, other);
            Assert.Equal(HttpStatusCode.NotFound, status);
        }

        await h.ApproveAsync(owner, id);
        var (cartStatus, _) = await h.SendAsync(HttpMethod.Post, "/api/cart/custom-orders", other, new { customOrderId = id });
        Assert.Equal(HttpStatusCode.NotFound, cartStatus);

        var (guestStatus, _) = await h.SendAsync(HttpMethod.Post, "/api/cart/custom-orders", null, new { customOrderId = id });
        Assert.Equal(HttpStatusCode.Unauthorized, guestStatus);
    }

    [Fact]
    public async Task Approved_order_is_added_to_cart_once_with_quote_price_and_not_approved_order_is_rejected()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var fabric = await h.CreateFabricAsync();

        var quotedOnly = await h.CreateCustomOrderAsync(customer, fabric);
        await h.QuoteAsync(staff, quotedOnly);
        using (var notApproved = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/api/cart/custom-orders", customer, new { customOrderId = quotedOnly }))
        {
            Assert.Equal("Cart.CustomOrderNotApproved", G7TestHost.ErrorCode(notApproved));
        }

        var id = await h.CreateCustomOrderAsync(customer, fabric);
        await h.QuoteAsync(staff, id, price: 2150m);
        await h.ApproveAsync(customer, id);
        using (var cart = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, "/api/cart/custom-orders", customer, new { customOrderId = id }))
        {
            var line = Assert.Single(cart.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal("CustomOrder", line.GetProperty("kind").GetString());
            Assert.Equal(id, line.GetProperty("customOrderId").GetGuid());
            Assert.Equal(JsonValueKind.Null, line.GetProperty("productVariantId").ValueKind);
            Assert.Equal(JsonValueKind.Null, line.GetProperty("size").ValueKind);
            Assert.Equal(1, line.GetProperty("quantity").GetInt32());
            Assert.Equal(2150m, line.GetProperty("unitPrice").GetDecimal());
            Assert.Matches(@"^Özel dikim: Elbise \(OZ-\d{4}-\d{6}\)$", line.GetProperty("productName").GetString());
            // 2150 TL ≥ 1500 TL eşiği: kargo ücretsiz.
            Assert.Equal(0m, cart.RootElement.GetProperty("shippingFee").GetDecimal());
            Assert.Equal(2150m, cart.RootElement.GetProperty("total").GetDecimal());
        }

        using var twice = await h.ExpectAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/api/cart/custom-orders", customer, new { customOrderId = id });
        Assert.Equal("Cart.CustomOrderAlreadyInCart", G7TestHost.ErrorCode(twice));
    }

    [Fact]
    public async Task Custom_order_and_product_are_paid_together_custom_order_becomes_Paid_with_address_and_history()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m, stock: 5);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff, price: 2000m);

        var (orderId, paymentId) = await h.CheckoutAndPayAsync(customer, "Separate");

        using var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/custom-orders/{id}", customer);
        Assert.Equal("Paid", detail.RootElement.GetProperty("status").GetString());
        Assert.Equal("Moda Cad. No:10", detail.RootElement.GetProperty("shippingAddress").GetProperty("addressLine").GetString());
        Assert.Equal("Paid", detail.RootElement.GetProperty("statusHistory").EnumerateArray().Last().GetProperty("toStatus").GetString());

        using var order = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/orders/{orderId}", customer);
        Assert.Equal("Paid", order.RootElement.GetProperty("status").GetString());
        Assert.Equal("Separate", order.RootElement.GetProperty("shippingMode").GetString());
        // Separate: hazır ürün gönderimi (600) eşik altı 90 TL, özel dikim gönderimi (2000) ücretsiz.
        Assert.Equal(90m, order.RootElement.GetProperty("shippingFee").GetDecimal());
        Assert.Equal(2690m, order.RootElement.GetProperty("total").GetDecimal());

        var items = await h.PaymentItemsAsync(paymentId);
        Assert.Equal(3, items.Count);
        Assert.Contains(items, i => i.Type == "Shipping" && i.ItemRef == "shipping-0" && i.Amount == 90m);
        Assert.All(items, i => Assert.False(i.Refunded));
        Assert.Equal(4, await h.StockOfAsync(variantId));

        using var cart = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, "/api/cart", customer);
        Assert.Empty(cart.RootElement.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Failed_payment_keeps_custom_order_Approved()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff);

        await h.CheckoutAndPayAsync(customer, mode: "fail");

        Assert.Equal("Approved", await h.CustomOrderStatusAsync(staff, id));
    }

    [Fact]
    public async Task Paying_a_second_cart_with_an_already_paid_custom_order_refunds_only_that_item()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (userId, customer, _) = await h.RegisterCustomerAsync();
        var id = await h.ApprovedCustomOrderInCartAsync(customer, staff, price: 2000m);

        // İlk checkout ödenmeden aynı sepet ikinci kez checkout'a gidemez (önceki sipariş iptal olur); bu yüzden ikinci
        // sipariş doğrudan oluşturulup ilk ödeme bekletilir: iki ödeme formu açılır, önce ikinci ödenir.
        var addressId = await ShoppingTestHost.CreateAddressAsync(h.Client, customer);
        var (_, variantId) = await h.SeedVariantAsync(price: 1600m, stock: 3);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        using var firstCheckout = await h.ExpectAsync(HttpStatusCode.Created, HttpMethod.Post, "/api/checkout", customer, new { addressId });
        var firstPayment = firstCheckout.RootElement.GetProperty("paymentId").GetGuid();

        // Özel sipariş başka bir sepetten (aynı kullanıcının tekrar checkout'u değil) ödenmiş gibi: doğrudan Paid yapılır.
        await using (var scope = h.App.Services.CreateAsyncScope())
        {
            var payment = scope.ServiceProvider.GetRequiredService<EsraAtolye.Application.Tailoring.CustomOrders.ICustomOrderPayment>();
            var uow = scope.ServiceProvider.GetRequiredService<EsraAtolye.Application.Common.Persistence.IUnitOfWork>();
            var paid = await payment.MarkPaidAsync(id, Guid.NewGuid(), userId,
                new EsraAtolye.Application.Tailoring.CustomOrders.PaidShippingAddress("Ayşe", "+90 555 000 00 00", "İstanbul", "Kadıköy", "Örnek Sk."),
                DateTimeOffset.UtcNow);
            Assert.True(paid.IsSuccess);
            await uow.SaveChangesAsync();
        }

        using var callback = await ShoppingTestHost.CallbackAsync(h.Client, firstPayment, "success");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Contains("status=success", callback.Headers.Location!.ToString());

        var items = await h.PaymentItemsAsync(firstPayment);
        var refunded = Assert.Single(items, i => i.Refunded);
        Assert.Equal(2000m, refunded.Amount);
        Assert.Equal("PartiallyRefunded", await h.PaymentStatusAsync(firstPayment));
        Assert.Equal(2, await h.StockOfAsync(variantId));
    }

    [Fact]
    public async Task Detail_links_the_paid_order_after_payment_for_customer_and_workshop()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var customOrderId = await h.ApprovedCustomOrderInCartAsync(customer, staff);

        using (var before = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/custom-orders/{customOrderId}", customer))
        {
            Assert.Equal(JsonValueKind.Null, before.RootElement.GetProperty("paidOrder").ValueKind);
        }

        var (orderId, _) = await h.CheckoutAndPayAsync(customer);
        using var order = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/orders/{orderId}", customer);
        var orderNo = order.RootElement.GetProperty("orderNo").GetString();

        foreach (var (url, token) in new[] { ($"/api/custom-orders/{customOrderId}", customer), ($"/api/workshop/custom-orders/{customOrderId}", staff) })
        {
            using var detail = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, url, token);
            var paid = detail.RootElement.GetProperty("paidOrder");
            Assert.Equal(orderId, paid.GetProperty("id").GetGuid());
            Assert.Equal(orderNo, paid.GetProperty("orderNo").GetString());
        }

        // Durum güncellemesinin yanıtı da bağlantıyı taşır (ön yüz önbelleği bu yanıtla yenilenir).
        using var cutting = await h.SetCustomOrderStatusAsync(staff, customOrderId, "Cutting");
        Assert.Equal(orderId, cutting.RootElement.GetProperty("paidOrder").GetProperty("id").GetGuid());
    }
}
