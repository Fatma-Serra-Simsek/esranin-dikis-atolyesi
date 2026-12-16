using System.Net;
using System.Text.Json;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Catalog.Seed;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EsraAtolye.IntegrationTests.Catalog;

public sealed class CatalogSeederTests : IAsyncLifetime
{
    private string _seedDbConnection = string.Empty;
    private string _tempStorageDir = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException("ConnectionStrings__Default ortam değişkeni tanımlı olmalı.");
        var builder = new NpgsqlConnectionStringBuilder(baseConnection);
        builder.Database = $"{builder.Database}_seed_{Guid.NewGuid():N}"[..48];
        _seedDbConnection = builder.ConnectionString;

        _tempStorageDir = Path.Combine(Path.GetTempPath(), $"esra-seed-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempStorageDir);

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    public async Task DisposeAsync()
    {
        if (!string.IsNullOrEmpty(_seedDbConnection))
        {
            NpgsqlConnection.ClearAllPools();
            await using var context = CreateContext();
            await context.Database.EnsureDeletedAsync();
        }

        if (!string.IsNullOrEmpty(_tempStorageDir) && Directory.Exists(_tempStorageDir))
        {
            Directory.Delete(_tempStorageDir, recursive: true);
        }
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_seedDbConnection)
            .UseSnakeCaseNamingConvention()
            .Options);

    [Fact]
    public async Task Seeder_populates_catalog_once_and_serves_webp_images_under_300kb()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Default", _seedDbConnection);
            builder.UseSetting("Seed:Catalog", "true");
            builder.UseSetting("Storage:LocalRoot", _tempStorageDir);
        });

        using var client = factory.CreateClient();

        // Beklenen sayılar seed dosyalarından okunur; örnek veri değişince test kırılmaz.
        var expectedCategories = await CountSeedItemsAsync("categories.json");
        var expectedProducts = await CountSeedItemsAsync("products.json");
        var expectedFabrics = await CountSeedItemsAsync("fabrics.json");

        // İlk açılışta seed dosyalarındaki bütün kayıtlar yüklenmiş olmalı.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(expectedCategories, await db.Set<Category>().CountAsync());
            Assert.Equal(expectedProducts, await db.Set<Product>().CountAsync());
            Assert.Equal(expectedFabrics, await db.Set<Fabric>().CountAsync());

            var productImages = await db.Set<ProductImage>().Select(i => i.Url).ToListAsync();
            var fabricImages = await db.Set<FabricImage>().Select(i => i.Url).ToListAsync();
            Assert.NotEmpty(productImages);
            Assert.NotEmpty(fabricImages);

            // Tüm görseller .webp ve 300 KB'tan küçük olmalı; /uploads adresinden açılmalı.
            foreach (var url in productImages.Concat(fabricImages))
            {
                Assert.StartsWith("/uploads/", url, StringComparison.Ordinal);
                Assert.EndsWith(".webp", url, StringComparison.OrdinalIgnoreCase);
            }

            using var imageResponse = await client.GetAsync(productImages[0]);
            Assert.Equal(HttpStatusCode.OK, imageResponse.StatusCode);
            var bytes = await imageResponse.Content.ReadAsByteArrayAsync();
            Assert.InRange(bytes.Length, 1, 300 * 1024);

            using var fabricImageResponse = await client.GetAsync(fabricImages[0]);
            Assert.Equal(HttpStatusCode.OK, fabricImageResponse.StatusCode);
            var fabricBytes = await fabricImageResponse.Content.ReadAsByteArrayAsync();
            Assert.InRange(fabricBytes.Length, 1, 300 * 1024);
        }

        // İkinci kez çağrıldığında kayıtlar çoğalmamalı.
        await CatalogSeeder.SeedAsync(factory.Services, _tempStorageDir);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(expectedCategories, await db.Set<Category>().CountAsync());
            Assert.Equal(expectedProducts, await db.Set<Product>().CountAsync());
            Assert.Equal(expectedFabrics, await db.Set<Fabric>().CountAsync());
        }
    }

    [Fact]
    public async Task Seeder_does_not_run_when_disabled()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Default", _seedDbConnection);
            builder.UseSetting("Seed:Catalog", "false");
            builder.UseSetting("Storage:LocalRoot", _tempStorageDir);
        });

        using var _ = factory.CreateClient();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.Set<Category>().CountAsync());
        Assert.Equal(0, await db.Set<Product>().CountAsync());
        Assert.Equal(0, await db.Set<Fabric>().CountAsync());
    }

    private static async Task<int> CountSeedItemsAsync(string fileName)
    {
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Catalog", "Seed", fileName));
        using var document = await JsonDocument.ParseAsync(stream);
        var count = document.RootElement.GetArrayLength();
        Assert.True(count > 0, $"Seed dosyası boş: {fileName}");
        return count;
    }
}
