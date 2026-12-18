using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Ordering;

public sealed class AddressEndpointTests(WebApplicationFactory<Program> factory)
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

    private static async Task<string> RegisterAndGetTokenAsync(HttpClient client)
    {
        var email = $"adres-{Guid.NewGuid():N}@example.com";
        using var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Adres Kullanıcısı"
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task Unauthenticated_request_returns_401()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync("/api/addresses");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Crud_and_cross_user_isolation_work()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var user1Token = await RegisterAndGetTokenAsync(client);
        var user2Token = await RegisterAndGetTokenAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user1Token);

        // Create first address (isDefault false -> becomes true)
        using var createRes = await client.PostAsJsonAsync("/api/addresses", new
        {
            title = "Ev",
            fullName = "Ayşe Yılmaz",
            phone = "+90 555 111 22 33",
            city = "İstanbul",
            district = "Kadıköy",
            addressLine = "Caferağa Mah. Moda Cad. No: 10",
            isDefault = false
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        Guid addressId;
        using (var doc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync()))
        {
            addressId = doc.RootElement.GetProperty("id").GetGuid();
            Assert.True(doc.RootElement.GetProperty("isDefault").GetBoolean());
        }

        // Update address
        using var updateRes = await client.PutAsJsonAsync($"/api/addresses/{addressId}", new
        {
            title = "Evim",
            fullName = "Ayşe Yılmaz",
            phone = "+90 555 111 22 33",
            city = "İstanbul",
            district = "Beşiktaş",
            addressLine = "Barbaros Bulvarı No: 20",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        // User 2 cannot update or delete User 1's address -> 404
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user2Token);
        using var otherUpdateRes = await client.PutAsJsonAsync($"/api/addresses/{addressId}", new
        {
            title = "X",
            fullName = "Başkası",
            phone = "+90 555 111 22 33",
            city = "Ankara",
            district = "Çankaya",
            addressLine = "Deneme Sok. No: 1",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.NotFound, otherUpdateRes.StatusCode);

        using var otherDeleteRes = await client.DeleteAsync($"/api/addresses/{addressId}");
        Assert.Equal(HttpStatusCode.NotFound, otherDeleteRes.StatusCode);

        // User 1 deletes own address -> 204
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user1Token);
        using var delRes = await client.DeleteAsync($"/api/addresses/{addressId}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
    }
}
