using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Cart;

public sealed class CartEndpointTests(WebApplicationFactory<Program> factory)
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

    private static async Task<(Guid ProductId, Guid VariantId)> SeedProductAsync(
        WebApplicationFactory<Program> appFactory,
        decimal price = 500m,
        int stock = 5)
    {
        using var scope = appFactory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var category = Category.Create($"Kat {suffix}", $"kat-{suffix}", 1, true).Value;
        var product = Product.Create(category.Id, $"Elbise {suffix}", $"elbise-{suffix}", null, price, null, DateTimeOffset.UtcNow).Value;
        var variant = product.AddVariant("M", stock).Value;

        db.Set<Category>().Add(category);
        db.Set<Product>().Add(product);
        await db.SaveChangesAsync();

        return (product.Id, variant.Id);
    }

    [Fact]
    public async Task Guest_cart_flow_add_get_update_remove_and_merge_works()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var (_, variantId) = await SeedProductAsync(appFactory, price: 600m, stock: 10);

        // 1. Boş sepet
        using var emptyRes = await client.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.OK, emptyRes.StatusCode);
        using (var doc = JsonDocument.Parse(await emptyRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(Guid.Empty.ToString(), doc.RootElement.GetProperty("id").GetString());
            Assert.Equal(0m, doc.RootElement.GetProperty("shippingFee").GetDecimal());
            Assert.Equal(1, doc.RootElement.GetProperty("shippingOptions").GetArrayLength());
        }

        // 2. Misafir ilk ekleme -> X-Guest-Token başlığı döner
        using var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 2 });
        Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        Assert.True(addRes.Headers.TryGetValues("X-Guest-Token", out var tokens));
        var guestToken = Assert.Single(tokens);
        Assert.StartsWith("g_", guestToken, StringComparison.Ordinal);

        Guid itemId;
        using (var doc = JsonDocument.Parse(await addRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(2, doc.RootElement.GetProperty("itemCount").GetInt32());
            Assert.Equal(1200m, doc.RootElement.GetProperty("subtotal").GetDecimal());
            Assert.Equal(90m, doc.RootElement.GetProperty("shippingFee").GetDecimal());
            Assert.Equal(1290m, doc.RootElement.GetProperty("total").GetDecimal());
            itemId = doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        }

        // 3. Adet güncelle -> eşik üstü (3 * 600 = 1800 -> kargo 0)
        using var patchReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/cart/items/{itemId}")
        {
            Content = JsonContent.Create(new { quantity = 3 })
        };
        patchReq.Headers.Add("X-Guest-Token", guestToken);
        using var patchRes = await client.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);
        using (var doc = JsonDocument.Parse(await patchRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1800m, doc.RootElement.GetProperty("subtotal").GetDecimal());
            Assert.Equal(0m, doc.RootElement.GetProperty("shippingFee").GetDecimal());
            Assert.Equal(1800m, doc.RootElement.GetProperty("total").GetDecimal());
        }

        // 4. Kayıt ol ve misafir sepetini birleştir
        var email = $"sepet-{Guid.NewGuid():N}@example.com";
        using var regRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Sepet Müşterisi"
        });
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        using var regDoc = JsonDocument.Parse(await regRes.Content.ReadAsStringAsync());
        var jwt = regDoc.RootElement.GetProperty("accessToken").GetString()!;

        using var mergeReq = new HttpRequestMessage(HttpMethod.Post, "/api/cart/merge");
        mergeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        mergeReq.Headers.Add("X-Guest-Token", guestToken);
        using var mergeRes = await client.SendAsync(mergeReq);
        Assert.Equal(HttpStatusCode.OK, mergeRes.StatusCode);
        using (var doc = JsonDocument.Parse(await mergeRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(3, doc.RootElement.GetProperty("itemCount").GetInt32());
            itemId = doc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        }

        // 5. Kalem sil
        using var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/cart/items/{itemId}");
        delReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        using var delRes = await client.SendAsync(delReq);
        Assert.Equal(HttpStatusCode.OK, delRes.StatusCode);
        using (var doc = JsonDocument.Parse(await delRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("itemCount").GetInt32());
        }
    }

    [Fact]
    public async Task Deactivated_product_is_removed_from_cart_on_read()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var (productId, variantId) = await SeedProductAsync(appFactory, price: 400m, stock: 5);

        using var addRes = await client.PostAsJsonAsync("/api/cart/items", new { productVariantId = variantId, quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        var guestToken = addRes.Headers.GetValues("X-Guest-Token").Single();

        using (var scope = appFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var product = await db.Set<Product>().FindAsync(productId);
            Assert.NotNull(product);
            product.Deactivate();
            await db.SaveChangesAsync();
        }

        using var getReq = new HttpRequestMessage(HttpMethod.Get, "/api/cart");
        getReq.Headers.Add("X-Guest-Token", guestToken);
        using var getRes = await client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        using var doc = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
        Assert.Equal(0, doc.RootElement.GetProperty("itemCount").GetInt32());
        Assert.Empty(doc.RootElement.GetProperty("items").EnumerateArray());
    }
}
