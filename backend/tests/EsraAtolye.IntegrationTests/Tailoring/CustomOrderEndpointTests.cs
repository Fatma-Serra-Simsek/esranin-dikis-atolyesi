using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Tailoring;

public sealed class CustomOrderEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/custom-orders";

    // Seed'deki sabit seçenek kimlikleri (7e3a1c10-5d2b-4f6a-9c02-00000000TGNN).
    private static Guid Option(int template, int group, int order) =>
        Guid.Parse($"7e3a1c10-5d2b-4f6a-9c02-00000000{template}{group}{order:D2}");

    /// <summary>Elbise: yuvarlak yaka, kısa kol, mini, cepsiz, fermuar.</summary>
    private static readonly Guid[] DressDefaults = [Option(2, 1, 1), Option(2, 2, 1), Option(2, 3, 1), Option(2, 4, 1), Option(2, 5, 1)];

    private static readonly object[] DressMeasurements =
    [
        new { measurementCode = "bust", valueCm = 90 },
        new { measurementCode = "waist", valueCm = 72.5 },
        new { measurementCode = "hip", valueCm = 98 },
        new { measurementCode = "shoulder-width", valueCm = 40 },
        new { measurementCode = "shoulder-to-ankle", valueCm = 130 }
    ];

    private sealed record Setup(
        WebApplicationFactory<Program> App,
        HttpClient Client,
        string Token,
        Guid AddressId,
        Guid FabricId,
        Guid OutOfStockFabricId,
        Guid InactiveFabricId) : IDisposable
    {
        public void Dispose()
        {
            Client.Dispose();
            App.Dispose();
        }
    }

    private async Task<Setup> SetupAsync()
    {
        var app = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(app);
        var client = ShoppingTestHost.CreateClient(app);
        var (_, token, _) = await ShoppingTestHost.RegisterUserAsync(client);
        var addressId = await ShoppingTestHost.CreateAddressAsync(client, token);

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var inStock = Fabric.Create($"Lacivert Krep {suffix}", "Krep", "Lacivert", "%100 polyester",
            StretchLevel.Low, ThicknessLevel.Medium, null, 300m, 12m, isActive: true).Value;
        var outOfStock = Fabric.Create($"Bej Keten {suffix}", "Keten", "Bej", "%100 keten",
            StretchLevel.None, ThicknessLevel.Thin, null, 250m, 0m, isActive: true).Value;
        var inactive = Fabric.Create($"Pasif Saten {suffix}", "Saten", "Krem", "%100 polyester",
            StretchLevel.None, ThicknessLevel.Thin, null, 400m, 8m, isActive: false).Value;

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Set<Fabric>().AddRange(inStock, outOfStock, inactive);
            await db.SaveChangesAsync();
        }

        return new Setup(app, client, token, addressId, inStock.Id, outOfStock.Id, inactive.Id);
    }

    private static object DressRequest(Setup s, Guid? fabricId = null, Guid? addressId = null, Guid[]? optionIds = null, object[]? measurements = null) => new
    {
        templateId = TailoringTestHost.DressId,
        fabricId = fabricId ?? s.FabricId,
        addressId = addressId ?? s.AddressId,
        optionIds = optionIds ?? DressDefaults,
        measurements = measurements ?? DressMeasurements
    };

    private static async Task<(HttpStatusCode Status, JsonDocument Body)> PostAsync(Setup s, object body, string? token = null)
    {
        using var req = ShoppingTestHost.Authorized(HttpMethod.Post, Url, token ?? s.Token, body);
        using var res = await s.Client.SendAsync(req);
        return (res.StatusCode, JsonDocument.Parse(await res.Content.ReadAsStringAsync()));
    }

    private static async Task<(HttpStatusCode Status, JsonDocument Body)> GetAsync(Setup s, string url, string? token = null)
    {
        using var req = ShoppingTestHost.Authorized(HttpMethod.Get, url, token ?? s.Token);
        using var res = await s.Client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        return (res.StatusCode, JsonDocument.Parse(string.IsNullOrEmpty(text) ? "{}" : text));
    }

    [Fact]
    public async Task Successful_request_creates_order_in_AwaitingQuote_with_history_number_and_snapshots()
    {
        using var s = await SetupAsync();

        var (status, body) = await PostAsync(s, DressRequest(s));

        Assert.Equal(HttpStatusCode.Created, status);
        using (body)
        {
            var root = body.RootElement;
            Assert.Equal(
                ["id", "orderNo", "status", "design", "measurements", "shippingAddress", "trackingNo", "quotes", "statusHistory", "createdAt"],
                root.EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Matches(new Regex(@"^OZ-\d{4}-\d{6}$"), root.GetProperty("orderNo").GetString());
            Assert.Equal("AwaitingQuote", root.GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("trackingNo").ValueKind);
            Assert.Empty(root.GetProperty("quotes").EnumerateArray());

            var history = Assert.Single(root.GetProperty("statusHistory").EnumerateArray());
            Assert.Equal(JsonValueKind.Null, history.GetProperty("fromStatus").ValueKind);
            Assert.Equal("AwaitingQuote", history.GetProperty("toStatus").GetString());

            var design = root.GetProperty("design");
            Assert.Equal("DRESS", design.GetProperty("template").GetProperty("code").GetString());
            Assert.Equal(s.FabricId, design.GetProperty("fabric").GetProperty("id").GetGuid());
            Assert.StartsWith("Lacivert Krep", design.GetProperty("fabric").GetProperty("name").GetString());
            Assert.Equal(
                ["collar", "sleeve", "length", "pocket", "closure"],
                design.GetProperty("selectedOptions").EnumerateArray().Select(o => o.GetProperty("group").GetString()!).ToArray());

            var waist = root.GetProperty("measurements").EnumerateArray()
                .Single(m => m.GetProperty("measurementCode").GetString() == "waist");
            Assert.Equal(72.5m, waist.GetProperty("valueCm").GetDecimal());
            Assert.Equal("Kadıköy", root.GetProperty("shippingAddress").GetProperty("district").GetString());
        }
    }

    [Fact]
    public async Task Order_keeps_its_address_copy_when_the_address_changes_later()
    {
        using var s = await SetupAsync();
        var (_, created) = await PostAsync(s, DressRequest(s));
        var orderId = created.RootElement.GetProperty("id").GetGuid();
        created.Dispose();

        using (var update = ShoppingTestHost.Authorized(HttpMethod.Put, $"/api/addresses/{s.AddressId}", s.Token, new
        {
            title = "Ev",
            fullName = "Ayşe Yılmaz",
            phone = "+90 555 111 22 33",
            city = "İzmir",
            district = "Karşıyaka",
            addressLine = "Yeni Cad. No:1",
            isDefault = true
        }))
        using (var res = await s.Client.SendAsync(update))
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        var (status, body) = await GetAsync(s, $"{Url}/{orderId}");
        using (body)
        {
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal("Kadıköy", body.RootElement.GetProperty("shippingAddress").GetProperty("district").GetString());
        }
    }

    [Fact]
    public async Task Missing_option_group_returns_400_on_optionIds()
    {
        using var s = await SetupAsync();

        var (status, body) = await PostAsync(s, DressRequest(s, optionIds: DressDefaults[..4]));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Equal("Kapama seçilmedi.", body.RootElement.GetProperty("errors").GetProperty("optionIds")[0].GetString());
        }
    }

    [Fact]
    public async Task Empty_option_list_returns_400()
    {
        using var s = await SetupAsync();

        var (status, body) = await PostAsync(s, DressRequest(s, optionIds: []));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("optionIds", out _));
        }
    }

    [Fact]
    public async Task Option_of_another_template_returns_400()
    {
        using var s = await SetupAsync();
        Guid[] options = [.. DressDefaults, Option(3, 1, 2)];

        var (status, body) = await PostAsync(s, DressRequest(s, optionIds: options));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Contains(
                "Seçilen seçenek bu modele ait değil.",
                body.RootElement.GetProperty("errors").GetProperty("optionIds").EnumerateArray().Select(e => e.GetString()));
        }
    }

    [Fact]
    public async Task Missing_and_conditional_measurements_return_400()
    {
        using var s = await SetupAsync();
        Guid[] longSleeve = [Option(2, 1, 1), Option(2, 2, 2), Option(2, 3, 1), Option(2, 4, 1), Option(2, 5, 1)];

        var (status, body) = await PostAsync(s, DressRequest(s, optionIds: longSleeve, measurements: DressMeasurements[..4]));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            var errors = body.RootElement.GetProperty("errors");
            Assert.Equal("Boy (omuzdan ayak bileğine) zorunlu.", errors.GetProperty("measurements.shoulder-to-ankle")[0].GetString());
            Assert.Equal("Uzun kol seçtiğiniz için kol boyu zorunlu.", errors.GetProperty("measurements.arm-length")[0].GetString());
        }
    }

    [Fact]
    public async Task Out_of_range_measurement_returns_400_with_model_range()
    {
        using var s = await SetupAsync();
        object[] measurements =
        [
            new { measurementCode = "bust", valueCm = 90 },
            new { measurementCode = "waist", valueCm = 130 },
            new { measurementCode = "hip", valueCm = 98 },
            new { measurementCode = "shoulder-width", valueCm = 40 },
            new { measurementCode = "shoulder-to-ankle", valueCm = 130 }
        ];

        var (status, body) = await PostAsync(s, DressRequest(s, measurements: measurements));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Equal(
                "Bel çevresi 58 ile 118 cm arasında olmalı. Yazdığınız değeri kontrol edin.",
                body.RootElement.GetProperty("errors").GetProperty("measurements.waist")[0].GetString());
        }
    }

    [Fact]
    public async Task Out_of_stock_fabric_returns_400_on_fabricId()
    {
        using var s = await SetupAsync();

        var (status, body) = await PostAsync(s, DressRequest(s, fabricId: s.OutOfStockFabricId));

        using (body)
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Equal("Bu kumaş şu an stokta yok.", body.RootElement.GetProperty("errors").GetProperty("fabricId")[0].GetString());
        }
    }

    [Fact]
    public async Task Inactive_or_unknown_fabric_returns_404()
    {
        using var s = await SetupAsync();

        var (inactiveStatus, inactiveBody) = await PostAsync(s, DressRequest(s, fabricId: s.InactiveFabricId));
        var (unknownStatus, unknownBody) = await PostAsync(s, DressRequest(s, fabricId: Guid.NewGuid()));

        using (inactiveBody)
        using (unknownBody)
        {
            Assert.Equal(HttpStatusCode.NotFound, inactiveStatus);
            Assert.Equal("Catalog.FabricNotFound", inactiveBody.RootElement.GetProperty("code").GetString());
            Assert.Equal(HttpStatusCode.NotFound, unknownStatus);
        }
    }

    [Fact]
    public async Task Unknown_template_returns_404()
    {
        using var s = await SetupAsync();
        var body = new
        {
            templateId = Guid.NewGuid(),
            fabricId = s.FabricId,
            addressId = s.AddressId,
            optionIds = DressDefaults,
            measurements = DressMeasurements
        };

        var (status, response) = await PostAsync(s, body);

        using (response)
        {
            Assert.Equal(HttpStatusCode.NotFound, status);
            Assert.Equal("Tailoring.TemplateNotFound", response.RootElement.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task Address_of_another_user_returns_404()
    {
        using var s = await SetupAsync();
        var (_, otherToken, _) = await ShoppingTestHost.RegisterUserAsync(s.Client);
        var otherAddress = await ShoppingTestHost.CreateAddressAsync(s.Client, otherToken, "Diğer");

        var (status, body) = await PostAsync(s, DressRequest(s, addressId: otherAddress));

        using (body)
        {
            Assert.Equal(HttpStatusCode.NotFound, status);
            Assert.Equal("Ordering.AddressNotFound", body.RootElement.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task List_returns_only_own_orders_newest_first_and_others_order_is_404()
    {
        using var s = await SetupAsync();
        var (_, first) = await PostAsync(s, DressRequest(s));
        var (_, second) = await PostAsync(s, DressRequest(s));
        var firstId = first.RootElement.GetProperty("id").GetGuid();
        var secondId = second.RootElement.GetProperty("id").GetGuid();
        first.Dispose();
        second.Dispose();

        var (otherUserId, otherToken, _) = await ShoppingTestHost.RegisterUserAsync(s.Client);
        Assert.NotEqual(Guid.Empty, otherUserId);

        var (status, list) = await GetAsync(s, $"{Url}?page=1&pageSize=24");
        using (list)
        {
            Assert.Equal(HttpStatusCode.OK, status);
            var items = list.RootElement.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal([secondId, firstId], items.Select(i => i.GetProperty("id").GetGuid()).ToArray());
            Assert.Equal(2, list.RootElement.GetProperty("totalCount").GetInt32());
            Assert.Equal("Elbise", items[0].GetProperty("templateName").GetString());
            Assert.StartsWith("Lacivert Krep", items[0].GetProperty("fabricName").GetString());
            Assert.Equal(JsonValueKind.Null, items[0].GetProperty("latestQuotePrice").ValueKind);
        }

        var (otherList, otherBody) = await GetAsync(s, Url, otherToken);
        using (otherBody)
        {
            Assert.Equal(HttpStatusCode.OK, otherList);
            Assert.Empty(otherBody.RootElement.GetProperty("items").EnumerateArray());
        }

        var (otherGet, otherGetBody) = await GetAsync(s, $"{Url}/{firstId}", otherToken);
        using (otherGetBody)
        {
            Assert.Equal(HttpStatusCode.NotFound, otherGet);
            Assert.Equal("Tailoring.CustomOrderNotFound", otherGetBody.RootElement.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task Requests_without_login_return_401()
    {
        using var app = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(app);
        using var client = app.CreateClient();

        using var list = await client.GetAsync(Url);
        using var get = await client.GetAsync($"{Url}/{Guid.NewGuid()}");
        using var post = await client.PostAsync(Url, new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
    }
}
