using System.Text.Json;
using EsraAtolye.Domain.Tailoring;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Tailoring.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Tailoring;

public sealed class TailoringSeederTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Running_the_seeder_twice_does_not_add_records()
    {
        using var appFactory = TailoringTestHost.Create(factory);
        await TailoringTestHost.EnsureDatabaseReadyAsync(appFactory);
        var before = await CountAsync(appFactory);

        await TailoringSeeder.SeedAsync(appFactory.Services);

        var after = await CountAsync(appFactory);
        Assert.Equal(before, after);
        Assert.Equal((3, 33, 16), after);
    }

    [Fact]
    public void Seeded_dress_skirt_and_shirt_products_have_a_garment_template()
    {
        var seedRoot = Path.Combine(AppContext.BaseDirectory, "Catalog", "Seed");
        using var categories = JsonDocument.Parse(File.ReadAllText(Path.Combine(seedRoot, "categories.json")));
        using var products = JsonDocument.Parse(File.ReadAllText(Path.Combine(seedRoot, "products.json")));

        var categoryNames = categories.RootElement.EnumerateArray()
            .ToDictionary(c => c.GetProperty("id").GetGuid(), c => c.GetProperty("name").GetString());

        foreach (var product in products.RootElement.EnumerateArray())
        {
            var category = categoryNames[product.GetProperty("categoryId").GetGuid()];
            var name = product.GetProperty("name").GetString()!;
            var templateId = product.GetProperty("garmentTemplateId");

            Guid? expected = category switch
            {
                "Elbise" => TailoringSeeder.DressTemplateId,
                "Etek" => TailoringSeeder.SkirtTemplateId,
                "Bluz ve Gömlek" when name.Contains("Gömlek", StringComparison.Ordinal) => TailoringSeeder.ShirtTemplateId,
                _ => null
            };

            if (expected is null)
            {
                Assert.Equal(JsonValueKind.Null, templateId.ValueKind);
            }
            else
            {
                Assert.Equal(expected, templateId.GetGuid());
            }
        }
    }

    private static async Task<(int Templates, int Options, int Measurements)> CountAsync(
        WebApplicationFactory<Program> appFactory)
    {
        await using var scope = appFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (
            await db.Set<GarmentTemplate>().IgnoreAutoIncludes().CountAsync(),
            await db.Set<TemplateOption>().CountAsync(),
            await db.Set<TemplateMeasurement>().CountAsync());
    }
}
