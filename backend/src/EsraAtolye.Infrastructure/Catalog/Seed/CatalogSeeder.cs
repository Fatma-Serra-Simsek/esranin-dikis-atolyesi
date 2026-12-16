using System.Text.Json;
using System.Text.Json.Serialization;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EsraAtolye.Infrastructure.Catalog.Seed;

public static class CatalogSeeder
{
    public const string DefaultStorageRoot = "storage";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task SeedAsync(
        IServiceProvider services,
        string contentRootPath,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        var configuration = provider.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>("Seed:Catalog"))
        {
            return;
        }

        var dbContext = provider.GetRequiredService<AppDbContext>();
        if (await dbContext.Set<Category>().AnyAsync(cancellationToken))
        {
            return;
        }

        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("CatalogSeeder");
        var seedRoot = Path.Combine(AppContext.BaseDirectory, "Catalog", "Seed");
        var storageRoot = ResolveStorageRoot(configuration, contentRootPath);

        var categoriesSeed = await ReadSeedFileAsync<List<CategorySeedItem>>(
            Path.Combine(seedRoot, "categories.json"), cancellationToken);
        var productsSeed = await ReadSeedFileAsync<List<ProductSeedItem>>(
            Path.Combine(seedRoot, "products.json"), cancellationToken);
        var fabricsSeed = await ReadSeedFileAsync<List<FabricSeedItem>>(
            Path.Combine(seedRoot, "fabrics.json"), cancellationToken);

        var productsStorageDir = Path.Combine(storageRoot, "products");
        var fabricsStorageDir = Path.Combine(storageRoot, "fabrics");
        Directory.CreateDirectory(productsStorageDir);
        Directory.CreateDirectory(fabricsStorageDir);

        var categories = new List<Category>(categoriesSeed.Count);
        foreach (var item in categoriesSeed)
        {
            var category = EnsureSuccess(
                Category.Create(item.Name, item.Slug, item.SortOrder, item.IsActive, item.Id),
                $"Kategori ({item.Slug})");
            categories.Add(category);
        }

        var products = new List<Product>(productsSeed.Count);
        foreach (var item in productsSeed)
        {
            var product = EnsureSuccess(
                Product.Create(
                    item.CategoryId,
                    item.Name,
                    item.Slug,
                    item.Description,
                    item.Price,
                    item.GarmentTemplateId,
                    item.CreatedAt,
                    item.IsActive,
                    item.Id),
                $"Ürün ({item.Slug})");

            foreach (var variant in item.Variants)
            {
                EnsureSuccess(
                    product.AddVariant(variant.Size, variant.StockQuantity),
                    $"Ürün bedeni ({item.Slug}/{variant.Size})");
            }

            foreach (var image in item.Images)
            {
                CopyImage(
                    Path.Combine(seedRoot, "images", "products", image.FileName),
                    Path.Combine(productsStorageDir, image.FileName));
                EnsureSuccess(
                    product.AddImage($"/uploads/products/{image.FileName}", image.SortOrder),
                    $"Ürün görseli ({item.Slug}/{image.FileName})");
            }

            products.Add(product);
        }

        var fabrics = new List<Fabric>(fabricsSeed.Count);
        foreach (var item in fabricsSeed)
        {
            var fabric = EnsureSuccess(
                Fabric.Create(
                    item.Name,
                    item.Type,
                    item.Color,
                    item.Composition,
                    item.StretchLevel,
                    item.ThicknessLevel,
                    item.CareInstructions,
                    item.PricePerMeter,
                    item.StockMeters,
                    item.IsActive,
                    item.Id),
                $"Kumaş ({item.Name})");

            foreach (var image in item.Images)
            {
                CopyImage(
                    Path.Combine(seedRoot, "images", "fabrics", image.FileName),
                    Path.Combine(fabricsStorageDir, image.FileName));
                EnsureSuccess(
                    fabric.AddImage($"/uploads/fabrics/{image.FileName}", image.SortOrder),
                    $"Kumaş görseli ({item.Name}/{image.FileName})");
            }

            fabrics.Add(fabric);
        }

        dbContext.Set<Category>().AddRange(categories);
        dbContext.Set<Product>().AddRange(products);
        dbContext.Set<Fabric>().AddRange(fabrics);

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Örnek katalog verisi yüklendi: {CategoryCount} kategori, {ProductCount} ürün, {FabricCount} kumaş.",
            categories.Count,
            products.Count,
            fabrics.Count);
    }

    public static string ResolveStorageRoot(IConfiguration configuration, string contentRootPath)
    {
        var configured = configuration["Storage:LocalRoot"];
        var root = string.IsNullOrWhiteSpace(configured) ? DefaultStorageRoot : configured;
        return Path.IsPathRooted(root) ? root : Path.GetFullPath(Path.Combine(contentRootPath, root));
    }

    private static async Task<T> ReadSeedFileAsync<T>(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var data = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
        return data ?? throw new InvalidOperationException($"Seed dosyası okunamadı: {path}");
    }

    private static void CopyImage(string sourcePath, string targetPath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException($"Seed görseli bulunamadı: {sourcePath}", sourcePath);
        }

        File.Copy(sourcePath, targetPath, overwrite: true);
    }

    private static T EnsureSuccess<T>(Result<T> result, string context) =>
        result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Seed verisi domain kuralını ihlal ediyor ({context}): {result.Error.Code} - {result.Error.Message}");

    private sealed record CategorySeedItem(Guid Id, string Name, string Slug, int SortOrder, bool IsActive);

    private sealed record ProductVariantSeedItem(string Size, int StockQuantity);

    private sealed record SeedImageItem(string FileName, int SortOrder);

    private sealed record ProductSeedItem(
        Guid Id,
        Guid CategoryId,
        string Name,
        string Slug,
        string? Description,
        decimal Price,
        Guid? GarmentTemplateId,
        bool IsActive,
        DateTimeOffset CreatedAt,
        List<ProductVariantSeedItem> Variants,
        List<SeedImageItem> Images);

    private sealed record FabricSeedItem(
        Guid Id,
        string Name,
        string Type,
        string Color,
        string Composition,
        StretchLevel StretchLevel,
        ThicknessLevel ThicknessLevel,
        string? CareInstructions,
        decimal PricePerMeter,
        decimal StockMeters,
        bool IsActive,
        List<SeedImageItem> Images);
}
