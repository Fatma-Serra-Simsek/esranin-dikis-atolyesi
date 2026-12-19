using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Notifications;
using EsraAtolye.Infrastructure.Payments;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static EsraAtolye.IntegrationTests.Common.ShoppingTestHost;

namespace EsraAtolye.IntegrationTests.Ordering;

/// <summary>g5-19: satın alma kuralları, sorun 4a ve 4b, ödeme kalemleri ve yetki (Fake sağlayıcı ile).</summary>
public sealed class PurchaseRulesTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private async Task<WebApplicationFactory<Program>> CreateReadyFactoryAsync()
    {
        var appFactory = ShoppingTestHost.Create(factory);
        await EnsureDatabaseReadyAsync(appFactory);
        return appFactory;
    }

    private static async Task<(Order Order, Payment Payment, int Stock)> LoadAsync(
        WebApplicationFactory<Program> appFactory,
        Guid orderId,
        Guid paymentId,
        Guid variantId)
    {
        using var scope = appFactory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = await db.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId);
        var payment = await db.Set<Payment>().AsNoTracking().Include(p => p.Items).SingleAsync(p => p.Id == paymentId);
        var stock = await db.Set<ProductVariant>().AsNoTracking().Where(v => v.Id == variantId).Select(v => v.StockQuantity).SingleAsync();
        return (order, payment, stock);
    }

    private static async Task<int> CartItemCountAsync(HttpClient client, string token)
    {
        using var req = Authorized(HttpMethod.Get, "/api/cart", token);
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("itemCount").GetInt32();
    }

    [Fact]
    public async Task Successful_purchase_writes_payment_item_transactions_including_shipping_and_sends_two_emails()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, token, email) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 600m, stock: 5);
        await AddToCartAsync(client, token, variantId, 2);

        var (orderId, paymentId, amount) = await CheckoutAsync(client, token, addressId);
        Assert.Equal(1290m, amount);

        using var cb = await CallbackAsync(client, paymentId, "success");
        Assert.Equal(HttpStatusCode.Redirect, cb.StatusCode);
        Assert.EndsWith($"/odeme/sonuc?status=success&orderId={orderId}", cb.Headers.Location?.ToString());

        var (order, payment, stock) = await LoadAsync(appFactory, orderId, paymentId, variantId);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.NotNull(order.PaidAt);
        Assert.Equal(3, stock);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal(0, await CartItemCountAsync(client, token)); // sepet boşaldı

        // 17 Aralık kararı: her sipariş satırı ve kargo ayrı kalem; hepsinin işlem numarası kayıtlı.
        Assert.Equal(2, payment.Items.Count);
        Assert.All(payment.Items, i => Assert.False(string.IsNullOrWhiteSpace(i.TransactionId)));
        var shipping = Assert.Single(payment.Items, i => i.ItemType == PaymentItemType.Shipping);
        Assert.Equal(90m, shipping.Amount);
        Assert.Equal(1200m, payment.Items.Single(i => i.ItemType == PaymentItemType.OrderItem).Amount);
        Assert.Equal(payment.Amount, payment.Items.Sum(i => i.Amount));

        var emails = appFactory.Services.GetRequiredService<InMemoryEmailSender>().SentEmails;
        Assert.Equal(2, emails.Count);
        Assert.Contains(emails, m => m.ToEmail == email);
        Assert.Contains(emails, m => m.ToEmail == "esra@example.test");
    }

    [Fact]
    public async Task Failed_payment_keeps_order_pending_and_cart_intact()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 450m, stock: 4);
        await AddToCartAsync(client, token, variantId, 2);
        var (orderId, paymentId, _) = await CheckoutAsync(client, token, addressId);

        using var cb = await CallbackAsync(client, paymentId, "fail");
        Assert.Equal(HttpStatusCode.Redirect, cb.StatusCode);
        Assert.Contains($"status=failed&orderId={orderId}&reason=payment-failed", cb.Headers.Location?.ToString());

        var (order, payment, stock) = await LoadAsync(appFactory, orderId, paymentId, variantId);
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Null(order.PaidAt);
        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal(4, stock);
        Assert.Equal(2, await CartItemCountAsync(client, token)); // sepet duruyor
        Assert.Empty(appFactory.Services.GetRequiredService<InMemoryEmailSender>().SentEmails);
    }

    [Fact]
    public async Task Repeated_callback_is_not_processed_twice_and_redirects_to_same_result()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 800m, stock: 3);
        await AddToCartAsync(client, token, variantId, 1);
        var (orderId, paymentId, _) = await CheckoutAsync(client, token, addressId);

        using var first = await CallbackAsync(client, paymentId, "success");
        using var second = await CallbackAsync(client, paymentId, "success");

        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);
        Assert.Equal(first.Headers.Location, second.Headers.Location);

        var (order, payment, stock) = await LoadAsync(appFactory, orderId, paymentId, variantId);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal(2, stock); // stok bir kez düştü
        Assert.Equal(2, appFactory.Services.GetRequiredService<InMemoryEmailSender>().SentEmails.Count);
    }

    [Theory]
    [InlineData("tampered-price")]
    [InlineData("bad-signature")]
    public async Task Callback_with_amount_or_signature_mismatch_is_rejected_and_changes_nothing(string mode)
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 500m, stock: 2);
        await AddToCartAsync(client, token, variantId, 1);
        var (orderId, paymentId, _) = await CheckoutAsync(client, token, addressId);

        using var res = await CallbackAsync(client, paymentId, mode);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        var (order, payment, stock) = await LoadAsync(appFactory, orderId, paymentId, variantId);
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Null(order.PaidAt);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(2, stock);
        Assert.Empty(appFactory.Services.GetRequiredService<InMemoryEmailSender>().SentEmails);

        // Sepet korunur; ardından gelen gerçek başarılı geri dönüş işlenebilir.
        using var ok = await CallbackAsync(client, paymentId, "success");
        Assert.Contains("status=success", ok.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Issue_4a_two_users_pay_for_last_item_at_the_same_time_one_paid_other_refunded()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client1 = CreateClient(appFactory);
        using var client2 = CreateClient(appFactory);
        var (_, token1, _) = await RegisterUserAsync(client1);
        var (_, token2, _) = await RegisterUserAsync(client2);
        var address1 = await CreateAddressAsync(client1, token1);
        var address2 = await CreateAddressAsync(client2, token2);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 900m, stock: 1);

        await AddToCartAsync(client1, token1, variantId, 1);
        await AddToCartAsync(client2, token2, variantId, 1);
        var (order1, payment1, _) = await CheckoutAsync(client1, token1, address1);
        var (order2, payment2, _) = await CheckoutAsync(client2, token2, address2);

        // İki başarılı geri dönüş aynı anda gelir.
        var responses = await Task.WhenAll(
            CallbackAsync(client1, payment1, "success"),
            CallbackAsync(client2, payment2, "success"));
        var locations = responses.Select(r => r.Headers.Location?.ToString() ?? string.Empty).ToArray();
        foreach (var r in responses)
        {
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
            r.Dispose();
        }

        Assert.Single(locations, l => l.Contains("status=success", StringComparison.Ordinal));
        Assert.Single(locations, l => l.Contains("status=failed", StringComparison.Ordinal)
            && l.Contains("reason=out-of-stock-refunded", StringComparison.Ordinal));

        var r1 = await LoadAsync(appFactory, order1, payment1, variantId);
        var r2 = await LoadAsync(appFactory, order2, payment2, variantId);
        var results = new[] { r1, r2 };

        var winner = Assert.Single(results, r => r.Order.Status == OrderStatus.Paid);
        Assert.Equal(PaymentStatus.Succeeded, winner.Payment.Status);

        var loser = Assert.Single(results, r => r.Order.Status == OrderStatus.Cancelled);
        Assert.Equal(PaymentStatus.Refunded, loser.Payment.Status);
        Assert.NotNull(loser.Order.PaidAt);
        Assert.Equal("out-of-stock-refunded", loser.Payment.OutcomeReason);

        Assert.Equal(0, r2.Stock); // stok 0; eksiye düşmedi
        var refunds = appFactory.Services.GetRequiredService<FakePaymentGateway>().RecordedRefunds;
        Assert.Single(refunds);
    }

    [Fact]
    public async Task Issue_4b_late_success_for_order_cancelled_by_new_checkout_is_refunded()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);
        var addressId = await CreateAddressAsync(client, token);
        var (_, variantId) = await SeedVariantAsync(appFactory, price: 700m, stock: 4);
        await AddToCartAsync(client, token, variantId, 1);

        var (oldOrderId, oldPaymentId, _) = await CheckoutAsync(client, token, addressId);
        var (newOrderId, newPaymentId, _) = await CheckoutAsync(client, token, addressId); // eski sipariş Cancelled

        using var lateCb = await CallbackAsync(client, oldPaymentId, "success");
        Assert.Equal(HttpStatusCode.Redirect, lateCb.StatusCode);
        Assert.Contains($"status=failed&orderId={oldOrderId}&reason=cancelled-order-refunded", lateCb.Headers.Location?.ToString());

        var old = await LoadAsync(appFactory, oldOrderId, oldPaymentId, variantId);
        Assert.Equal(OrderStatus.Cancelled, old.Order.Status);
        Assert.NotNull(old.Order.PaidAt);
        Assert.Equal(PaymentStatus.Refunded, old.Payment.Status);
        Assert.Equal(4, old.Stock); // iade edilen ödeme stoğa dokunmaz
        Assert.Single(appFactory.Services.GetRequiredService<FakePaymentGateway>().RecordedRefunds);

        // Yeni sipariş hâlâ ödenebilir; sepet korunmuştu.
        using var newCb = await CallbackAsync(client, newPaymentId, "success");
        Assert.Contains($"status=success&orderId={newOrderId}", newCb.Headers.Location?.ToString());
        var fresh = await LoadAsync(appFactory, newOrderId, newPaymentId, variantId);
        Assert.Equal(OrderStatus.Paid, fresh.Order.Status);
        Assert.Equal(3, fresh.Stock);
    }

    [Fact]
    public async Task Checkout_address_and_order_endpoints_require_token()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);

        using var checkout = await client.PostAsJsonAsync("/api/checkout", new { addressId = Guid.NewGuid() });
        using var addresses = await client.GetAsync("/api/addresses");
        using var addAddress = await client.PostAsJsonAsync("/api/addresses", AddressBody());
        using var orders = await client.GetAsync("/api/orders");
        using var order = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        using var merge = await client.PostAsync("/api/cart/merge", null);

        Assert.All(
            [checkout, addresses, addAddress, orders, order, merge],
            r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
    }
}
