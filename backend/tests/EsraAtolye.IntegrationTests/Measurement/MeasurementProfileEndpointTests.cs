using System.Net;
using System.Text.Json;
using EsraAtolye.IntegrationTests.Common;
using EsraAtolye.IntegrationTests.Tailoring;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Measurement;

public sealed class MeasurementProfileEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/measurements/profile";

    [Fact]
    public async Task Requests_without_login_return_401()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var get = await client.GetAsync(Url);
        using var put = await client.PutAsync(Url, JsonContent(new { name = "Benim ölçülerim", values = new[] { new { measurementCode = "waist", valueCm = 70 } } }));

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
    }

    [Fact]
    public async Task Get_returns_404_when_profile_does_not_exist()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using var req = ShoppingTestHost.Authorized(HttpMethod.Get, Url, token);
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.Equal("Measurement.ProfileNotFound", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Put_creates_the_profile_and_get_returns_it()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using var put = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[]
            {
                new { measurementCode = "hip", valueCm = 98 },
                new { measurementCode = "waist", valueCm = 72.5 }
            }
        });
        using var putRes = await client.SendAsync(put);
        Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);

        using var get = ShoppingTestHost.Authorized(HttpMethod.Get, Url, token);
        using var getRes = await client.SendAsync(get);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        using var doc = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal(["id", "name", "values", "updatedAt"], root.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal("Benim ölçülerim", root.GetProperty("name").GetString());
        var values = root.GetProperty("values").EnumerateArray()
            .Select(v => (Code: v.GetProperty("measurementCode").GetString()!, Value: v.GetProperty("valueCm").GetDecimal()))
            .ToArray();
        Assert.Equal([("waist", 72.5m), ("hip", 98m)], values);
    }

    [Fact]
    public async Task Put_merges_values_and_does_not_delete_codes_that_were_not_sent()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        // Etek ölçüleri
        using (var first = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[]
            {
                new { measurementCode = "waist", valueCm = 70 },
                new { measurementCode = "hip", valueCm = 96 },
                new { measurementCode = "skirt-length", valueCm = 60 }
            }
        }))
        using (var res = await client.SendAsync(first))
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        // Elbise ölçüleri: bel güncellenir, etek boyu silinmez.
        using var second = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[]
            {
                new { measurementCode = "waist", valueCm = 71 },
                new { measurementCode = "bust", valueCm = 90 },
                new { measurementCode = "shoulder-to-ankle", valueCm = 132 }
            }
        });
        using var secondRes = await client.SendAsync(second);
        Assert.Equal(HttpStatusCode.OK, secondRes.StatusCode);

        using var doc = JsonDocument.Parse(await secondRes.Content.ReadAsStringAsync());
        var values = doc.RootElement.GetProperty("values").EnumerateArray()
            .ToDictionary(v => v.GetProperty("measurementCode").GetString()!, v => v.GetProperty("valueCm").GetDecimal());
        Assert.Equal(71m, values["waist"]);
        Assert.Equal(96m, values["hip"]);
        Assert.Equal(60m, values["skirt-length"]);
        Assert.Equal(90m, values["bust"]);
        Assert.Equal(132m, values["shoulder-to-ankle"]);
    }

    [Fact]
    public async Task Put_returns_400_with_field_errors_in_turkish()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using var req = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[] { new { measurementCode = "waist", valueCm = 130 } }
        });
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Equal(
            "Bel çevresi 58 ile 118 cm arasında olmalı. Yazdığınız değeri kontrol edin.",
            errors.GetProperty("values.waist")[0].GetString());
    }

    [Theory]
    [InlineData("", "waist", 70.0, "name")]
    [InlineData("Benim ölçülerim", "elbow", 30.0, "values")]
    [InlineData("Benim ölçülerim", "hip", 98.25, "values.hip")]
    public async Task Put_rejects_invalid_name_unknown_code_and_precision(
        string name,
        string code,
        double value,
        string errorKey)
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using var req = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name,
            values = new object[] { new { measurementCode = code, valueCm = (decimal)value } }
        });
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("errors").TryGetProperty(errorKey, out _));
    }

    [Fact]
    public async Task Put_rejects_empty_values_and_too_long_name()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using var req = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = new string('a', 61),
            values = Array.Empty<object>()
        });
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("name", out _));
        Assert.True(errors.TryGetProperty("values", out _));
    }

    [Fact]
    public async Task Put_applies_the_ratio_rule_to_values_merged_with_the_stored_profile()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        using (var first = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[] { new { measurementCode = "waist", valueCm = 101 } }
        }))
        using (var res = await client.SendAsync(first))
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        // Yalnızca göğüs gönderilir; kayıtlı bel 101 ile birlikte bel > göğüs + 20 olur.
        using var second = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[] { new { measurementCode = "bust", valueCm = 80 } }
        });
        using var secondRes = await client.SendAsync(second);

        Assert.Equal(HttpStatusCode.BadRequest, secondRes.StatusCode);
        using var doc = JsonDocument.Parse(await secondRes.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("errors").TryGetProperty("values.waist", out _));
    }

    [Fact]
    public async Task Concurrent_first_puts_of_the_same_user_both_succeed_and_are_merged()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);

        // Profil yokken aynı anda gönderilen iki PUT benzersiz user_id'ye takılmadan 200 dönmelidir.
        using var waist = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[] { new { measurementCode = "waist", valueCm = 70 } }
        });
        using var hip = ShoppingTestHost.Authorized(HttpMethod.Put, Url, token, new
        {
            name = "Benim ölçülerim",
            values = new object[] { new { measurementCode = "hip", valueCm = 96 } }
        });
        var responses = await Task.WhenAll(client.SendAsync(waist), client.SendAsync(hip));
        try
        {
            Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        using var get = ShoppingTestHost.Authorized(HttpMethod.Get, Url, token);
        using var getRes = await client.SendAsync(get);
        using var doc = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
        var codes = doc.RootElement.GetProperty("values").EnumerateArray()
            .Select(v => v.GetProperty("measurementCode").GetString()!)
            .ToArray();
        Assert.Equal(["waist", "hip"], codes);
    }

    private static StringContent JsonContent(object body) =>
        new(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");
}
