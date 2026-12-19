using System.Net;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using static EsraAtolye.IntegrationTests.Common.ShoppingTestHost;

namespace EsraAtolye.IntegrationTests.Ordering;

/// <summary>g5-19: adres kuralları (varsayılan adres, 10 adres sınırı, başkasının adresi).</summary>
public sealed class AddressRulesTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static async Task<List<(Guid Id, string Title, bool IsDefault)>> ListAsync(HttpClient client, string token)
    {
        using var req = Authorized(HttpMethod.Get, "/api/addresses", token);
        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.EnumerateArray()
            .Select(a => (a.GetProperty("id").GetGuid(), a.GetProperty("title").GetString()!, a.GetProperty("isDefault").GetBoolean()))
            .ToList();
    }

    [Fact]
    public async Task Default_address_rules_hold_through_add_and_delete()
    {
        using var appFactory = ShoppingTestHost.Create(factory);
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);

        var first = await CreateAddressAsync(client, token, "A Ev", isDefault: false); // ilk adres her zaman varsayılan
        var second = await CreateAddressAsync(client, token, "B İş", isDefault: true);   // yeni varsayılan, eskisi düşer
        await CreateAddressAsync(client, token, "C Yazlık", isDefault: false);

        var list = await ListAsync(client, token);
        Assert.Single(list, a => a.IsDefault);
        Assert.True(list.Single(a => a.Id == second).IsDefault);
        Assert.False(list.Single(a => a.Id == first).IsDefault);

        // Varsayılan silinince başlığa göre ilk kalan varsayılan olur.
        using var del = Authorized(HttpMethod.Delete, $"/api/addresses/{second}", token);
        using var delRes = await client.SendAsync(del);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        list = await ListAsync(client, token);
        Assert.Equal(2, list.Count);
        Assert.Single(list, a => a.IsDefault);
        Assert.True(list.Single(a => a.Id == first).IsDefault);
    }

    [Fact]
    public async Task Eleventh_address_is_rejected_with_409_and_other_users_address_is_404()
    {
        using var appFactory = ShoppingTestHost.Create(factory);
        await EnsureDatabaseReadyAsync(appFactory);
        using var client = CreateClient(appFactory);
        var (_, token, _) = await RegisterUserAsync(client);
        var (_, otherToken, _) = await RegisterUserAsync(client);

        var ids = new List<Guid>();
        for (var i = 1; i <= 10; i++)
        {
            ids.Add(await CreateAddressAsync(client, token, $"Adres {i:D2}", isDefault: false));
        }

        using var eleventh = Authorized(HttpMethod.Post, "/api/addresses", token, AddressBody("Adres 11", false));
        using var res = await client.SendAsync(eleventh);
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        using (var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Ordering.AddressLimitReached", doc.RootElement.GetProperty("code").GetString());
        }

        Assert.Equal(10, (await ListAsync(client, token)).Count);
        Assert.Empty(await ListAsync(client, otherToken));

        using var foreignDelete = Authorized(HttpMethod.Delete, $"/api/addresses/{ids[0]}", otherToken);
        using var foreignRes = await client.SendAsync(foreignDelete);
        Assert.Equal(HttpStatusCode.NotFound, foreignRes.StatusCode);
    }
}
