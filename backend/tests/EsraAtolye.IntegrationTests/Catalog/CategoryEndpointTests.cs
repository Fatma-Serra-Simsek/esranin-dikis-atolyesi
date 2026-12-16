using System.Net;
using System.Text.Json;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Catalog;

public sealed class CategoryEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private WebApplicationFactory<Program> CreateFactory() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
        });

    [Fact]
    public async Task ListCategories_returns_only_active_categories_ordered_by_sortOrder()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var catB = Category.Create($"Beta-{suffix}", $"beta-{suffix}", 200, isActive: true).Value;
        var catA = Category.Create($"Alfa-{suffix}", $"alfa-{suffix}", 100, isActive: true).Value;
        var catPassive = Category.Create($"Pasif-{suffix}", $"pasif-{suffix}", 50, isActive: false).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().AddRange(catB, catA, catPassive);
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }

        try
        {
            using var client = appFactory.CreateClient();
            using var response = await client.GetAsync("/api/categories");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var ours = doc.RootElement.EnumerateArray()
                .Where(e => e.GetProperty("slug").GetString()!.EndsWith(suffix, StringComparison.Ordinal))
                .ToList();

            Assert.Equal(2, ours.Count);
            Assert.Equal(catA.Id, ours[0].GetProperty("id").GetGuid());
            Assert.Equal(catA.Name, ours[0].GetProperty("name").GetString());
            Assert.Equal(catA.Slug.Value, ours[0].GetProperty("slug").GetString());
            Assert.Equal(100, ours[0].GetProperty("sortOrder").GetInt32());
            Assert.True(ours[0].GetProperty("isActive").GetBoolean());

            Assert.Equal(catB.Id, ours[1].GetProperty("id").GetGuid());
            Assert.Equal(200, ours[1].GetProperty("sortOrder").GetInt32());
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = new[] { catA.Id, catB.Id, catPassive.Id };
            await db.Set<Category>().Where(c => ids.Contains(c.Id)).ExecuteDeleteAsync();
            scope.ServiceProvider.GetRequiredService<ICatalogCache>().InvalidateProducts();
        }
    }
}
