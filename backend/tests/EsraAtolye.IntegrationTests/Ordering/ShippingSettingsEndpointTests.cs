using System.Net;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Ordering;

/// <summary>g7-04: kargo ayarları. Testler sırayla çalıştığı için her test ayarı varsayılana (90 / 1500) geri döndürür.</summary>
public sealed class ShippingSettingsEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/workshop/shipping-settings";

    private static async Task RestoreDefaultsAsync(G7TestHost h, string staff)
    {
        using var _ = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Put, Url, staff, new { shippingFee = 90m, freeShippingThreshold = 1500m });
    }

    [Fact]
    public async Task Settings_can_be_read_and_updated_and_new_carts_use_new_fee_while_old_orders_keep_theirs()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, _) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var (oldOrderId, _) = await h.CheckoutAndPayAsync(customer);

        try
        {
            using (var current = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, Url, staff))
            {
                Assert.Equal(["shippingFee", "freeShippingThreshold", "updatedAt"], current.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
            }

            using (var updated = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Put, Url, staff, new { shippingFee = 49.9m, freeShippingThreshold = 500m }))
            {
                Assert.Equal(49.9m, updated.RootElement.GetProperty("shippingFee").GetDecimal());
                Assert.Equal(500m, updated.RootElement.GetProperty("freeShippingThreshold").GetDecimal());
            }

            await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
            using (var cart = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, "/api/cart", customer))
            {
                // 600 ≥ 500: yeni eşikle kargo ücretsiz.
                Assert.Equal(0m, cart.RootElement.GetProperty("shippingFee").GetDecimal());
            }

            // Eşik kapalı: her sepette ücret alınır.
            using (await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Put, Url, staff, new { shippingFee = 49.9m, freeShippingThreshold = (decimal?)null })) { }
            using (var cart = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, "/api/cart", customer))
            {
                Assert.Equal(49.9m, cart.RootElement.GetProperty("shippingFee").GetDecimal());
            }

            using var oldOrder = await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/orders/{oldOrderId}", customer);
            Assert.Equal(90m, oldOrder.RootElement.GetProperty("shippingFee").GetDecimal());
        }
        finally
        {
            await RestoreDefaultsAsync(h, staff);
        }
    }

    [Theory]
    [InlineData(-1, 1500, "shippingFee")]
    [InlineData(10000.01, 1500, "shippingFee")]
    [InlineData(90, 0, "freeShippingThreshold")]
    [InlineData(90, 1000000.01, "freeShippingThreshold")]
    [InlineData(90.123, 1500, "shippingFee")]
    public async Task Invalid_values_return_400_with_turkish_errors(double fee, double threshold, string field)
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();

        using var problem = await h.ExpectAsync(HttpStatusCode.BadRequest, HttpMethod.Put, Url, staff,
            new { shippingFee = (decimal)fee, freeShippingThreshold = (decimal)threshold });
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Shipping_settings_return_403_for_customer_and_401_without_token()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var (_, customer, _) = await h.RegisterCustomerAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await h.SendAsync(HttpMethod.Get, Url, customer)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await h.SendAsync(HttpMethod.Put, Url, customer, new { shippingFee = 1m })).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await h.SendAsync(HttpMethod.Get, Url, null)).Status);
    }
}
