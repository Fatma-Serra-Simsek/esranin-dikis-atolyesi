using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Tailoring;

public sealed class DesignTemplateEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ListDesignTemplates_returns_three_templates_in_skirt_dress_shirt_order_without_login()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync("/api/design/templates");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var items = doc.RootElement.EnumerateArray().ToList();
        Assert.Equal(["SKIRT", "DRESS", "SHIRT"], items.Select(i => i.GetProperty("code").GetString()!).ToArray());
        Assert.Equal(["Etek", "Elbise", "Gömlek"], items.Select(i => i.GetProperty("name").GetString()!).ToArray());
        Assert.Equal(
            [TailoringTestHost.SkirtId, TailoringTestHost.DressId, TailoringTestHost.ShirtId],
            items.Select(i => i.GetProperty("id").GetGuid()).ToArray());
        Assert.All(items, i => Assert.Equal(3, i.EnumerateObject().Count()));
    }

    [Fact]
    public async Task GetDesignTemplateOptions_for_skirt_has_no_collar_or_sleeve_group()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync($"/api/design/templates/{TailoringTestHost.SkirtId}/options");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal("SKIRT", root.GetProperty("template").GetProperty("code").GetString());

        var groups = root.GetProperty("optionGroups").EnumerateArray().ToList();
        Assert.Equal(["length", "pocket", "closure"], groups.Select(g => g.GetProperty("group").GetString()!).ToArray());
        Assert.Equal(
            ["mini", "midi", "maxi"],
            groups[0].GetProperty("options").EnumerateArray().Select(o => o.GetProperty("code").GetString()!).ToArray());

        var measurements = root.GetProperty("measurements").EnumerateArray()
            .Select(m => (Code: m.GetProperty("measurementCode").GetString()!, Required: m.GetProperty("isRequired").GetBoolean()))
            .ToArray();
        Assert.Equal([("waist", true), ("hip", true), ("skirt-length", true)], measurements);
    }

    [Fact]
    public async Task GetDesignTemplateOptions_for_dress_lists_groups_in_fixed_order_and_seed_order()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync($"/api/design/templates/{TailoringTestHost.DressId}/options");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var groups = doc.RootElement.GetProperty("optionGroups").EnumerateArray()
            .ToDictionary(
                g => g.GetProperty("group").GetString()!,
                g => g.GetProperty("options").EnumerateArray().Select(o => o.GetProperty("code").GetString()!).ToArray());

        Assert.Equal(["collar", "sleeve", "length", "pocket", "closure"], groups.Keys.ToArray());
        Assert.Equal(["round-neck", "v-neck", "square-neck"], groups["collar"]);
        Assert.Equal(["short-sleeve", "long-sleeve", "sleeveless"], groups["sleeve"]);
        Assert.Equal(["mini", "midi", "maxi"], groups["length"]);
        Assert.Equal(["no-pocket", "side-pocket"], groups["pocket"]);
        Assert.Equal(["zipper", "buttons"], groups["closure"]);

        var armLength = doc.RootElement.GetProperty("measurements").EnumerateArray()
            .Single(m => m.GetProperty("measurementCode").GetString() == "arm-length");
        Assert.False(armLength.GetProperty("isRequired").GetBoolean());
    }

    [Fact]
    public async Task GetDesignTemplateOptions_for_shirt_matches_the_shared_decisions_table()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync($"/api/design/templates/{TailoringTestHost.ShirtId}/options");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var groups = doc.RootElement.GetProperty("optionGroups").EnumerateArray()
            .ToDictionary(
                g => g.GetProperty("group").GetString()!,
                g => g.GetProperty("options").EnumerateArray().Select(o => o.GetProperty("code").GetString()!).ToArray());

        Assert.Equal(["classic-collar", "mandarin-collar", "camp-collar"], groups["collar"]);
        Assert.Equal(["short-sleeve", "three-quarter-sleeve", "long-sleeve"], groups["sleeve"]);
        Assert.Equal(["regular", "cropped", "tunic"], groups["length"]);
        Assert.Equal(["no-pocket", "chest-pocket"], groups["pocket"]);
        Assert.Equal(["buttons", "hidden-placket"], groups["closure"]);
    }

    [Fact]
    public async Task GetDesignTemplateOptions_returns_404_for_unknown_template()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        using var client = appFactory.CreateClient();

        using var res = await client.GetAsync($"/api/design/templates/{Guid.NewGuid()}/options");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.Equal("Tailoring.TemplateNotFound", doc.RootElement.GetProperty("code").GetString());
    }
}
