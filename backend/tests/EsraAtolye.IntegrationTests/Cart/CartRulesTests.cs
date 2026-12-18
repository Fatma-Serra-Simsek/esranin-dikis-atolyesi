using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using static EsraAtolye.IntegrationTests.Common.ShoppingTestHost;

namespace EsraAtolye.IntegrationTests.Cart;

/// <summary>g5-19: sepet kuralları (misafir token'ı ve CORS, stok aşımı, birleştirme sınırı, başka sepetin kalemi).</summary>
public sealed class CartRulesTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private async Task<WebApplicationFactory<Program>> CreateReadyFactoryAsync()
    {
        var appFactory = ShoppingTestHost.Create(factory);
        await EnsureDatabaseReadyAsync(appFactory);
        return appFactory;
    }

    private static async Task<(string GuestToken, Guid ItemId)> AddAsGuestAsync(HttpClient client, Guid variantId, int quantity, string? guestToken = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/cart/items")
        {
            Content = JsonContent.Create(new { productVariantId = variantId, quantity })
        };
        if (guestToken is not null)
        {
            req.Headers.Add("X-Guest-Token", guestToken);
        }

        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var token = guestToken ?? res.Headers.GetValues("X-Guest-Token").Single();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return (token, doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Guest_token_is_random_and_exposed_through_cors()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, variantId) = await SeedVariantAsync(appFactory);

        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/cart/items")
        {
            Content = JsonContent.Create(new { productVariantId = variantId, quantity = 1 })
        };
        req.Headers.Add("Origin", FrontendOrigin);
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var token = Assert.Single(res.Headers.GetValues("X-Guest-Token"));
        Assert.Matches("^g_[A-Za-z0-9_-]{43}$", token); // g_ + 32 bayt (base64url)
        Assert.Equal(FrontendOrigin, Assert.Single(res.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains(
            res.Headers.GetValues("Access-Control-Expose-Headers").SelectMany(v => v.Split(',', StringSplitOptions.TrimEntries)),
            h => string.Equals(h, "X-Guest-Token", StringComparison.OrdinalIgnoreCase));

        var (other, _) = await AddAsGuestAsync(client, variantId, 1);
        Assert.NotEqual(token, other);
    }

    [Fact]
    public async Task Quantity_above_stock_returns_409_InsufficientStock_on_add_and_update()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, variantId) = await SeedVariantAsync(appFactory, stock: 3);

        using var tooMany = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 4 });
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        using (var doc = JsonDocument.Parse(await tooMany.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Cart.InsufficientStock", doc.RootElement.GetProperty("code").GetString());
            Assert.Equal("Bu bedenden en fazla 3 adet alabilirsiniz.", doc.RootElement.GetProperty("detail").GetString());
        }

        var (guestToken, itemId) = await AddAsGuestAsync(client, variantId, 2);
        using var patch = new HttpRequestMessage(HttpMethod.Patch, $"/api/cart/items/{itemId}")
        {
            Content = JsonContent.Create(new { quantity = 5 })
        };
        patch.Headers.Add("X-Guest-Token", guestToken);
        using var patchRes = await client.SendAsync(patch);
        Assert.Equal(HttpStatusCode.Conflict, patchRes.StatusCode);
    }

    [Fact]
    public async Task Merge_sums_same_variant_and_caps_at_ten()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, variantId) = await SeedVariantAsync(appFactory, stock: 50);
        var (_, token, _) = await RegisterUserAsync(client);

        await AddToCartAsync(client, token, variantId, 7);
        var (guestToken, _) = await AddAsGuestAsync(client, variantId, 6);

        using var merge = Authorized(HttpMethod.Post, "/api/cart/merge", token);
        merge.Headers.Add("X-Guest-Token", guestToken);
        using var res = await client.SendAsync(merge);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var item = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(10, item.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task Item_of_another_cart_returns_404_for_update_and_delete()
    {
        using var appFactory = await CreateReadyFactoryAsync();
        using var client = CreateClient(appFactory);
        var (_, variantId) = await SeedVariantAsync(appFactory, stock: 10);

        var (_, foreignItemId) = await AddAsGuestAsync(client, variantId, 1);
        var (ownToken, _) = await AddAsGuestAsync(client, variantId, 1);

        using var patch = new HttpRequestMessage(HttpMethod.Patch, $"/api/cart/items/{foreignItemId}")
        {
            Content = JsonContent.Create(new { quantity = 2 })
        };
        patch.Headers.Add("X-Guest-Token", ownToken);
        using var patchRes = await client.SendAsync(patch);
        Assert.Equal(HttpStatusCode.NotFound, patchRes.StatusCode);

        var (_, userToken, _) = await RegisterUserAsync(client);
        await AddToCartAsync(client, userToken, variantId, 1);
        using var del = Authorized(HttpMethod.Delete, $"/api/cart/items/{foreignItemId}", userToken);
        using var delRes = await client.SendAsync(del);
        Assert.Equal(HttpStatusCode.NotFound, delRes.StatusCode);
    }
}
