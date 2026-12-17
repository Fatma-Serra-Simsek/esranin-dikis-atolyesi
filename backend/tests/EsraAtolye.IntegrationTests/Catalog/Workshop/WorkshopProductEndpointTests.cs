using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using EsraAtolye.IntegrationTests.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Catalog.Workshop;

public sealed class WorkshopProductEndpointTests(AuthorizationFixture authFixture)
    : IClassFixture<AuthorizationFixture>, IDisposable
{
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        "esra-atolye-workshop-products-tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
            builder.UseSetting("Storage:LocalRoot", _tempRoot);
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
        });

    private string CreateStoredImage(string folder, string fileName)
    {
        var dir = Path.Combine(_tempRoot, folder);
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, fileName), [0x52, 0x49, 0x46, 0x46]);
        return $"/uploads/{folder}/{fileName}";
    }

    [Fact]
    public async Task CreateProduct_generates_turkish_slug_appends_suffix_and_returns_409_on_explicit_duplicate()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var createdIds = new List<Guid>();

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            // 1. Ürün: Türkçe harfli addan slug üretimi
            var firstPayload = new
            {
                categoryId = category.Id,
                name = $"Çiçekli Şile Bezi Gömlek {suffix}",
                description = "Yazlık gömlek",
                price = 1249.90m,
                garmentTemplateId = (Guid?)null,
                variants = new[] { new { size = "M", stockQuantity = 4 }, new { size = "S", stockQuantity = 2 } },
                imageUrls = Array.Empty<string>()
            };

            string firstSlug;
            using (var res = await client.PostAsJsonAsync("/api/workshop/products", firstPayload))
            {
                Assert.Equal(HttpStatusCode.Created, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                createdIds.Add(root.GetProperty("id").GetGuid());
                firstSlug = root.GetProperty("slug").GetString()!;
                Assert.Equal($"cicekli-sile-bezi-gomlek-{suffix}", firstSlug);
                Assert.True(root.GetProperty("isActive").GetBoolean());
                // Beden sırası S, M olmalı
                var sizes = root.GetProperty("variants").EnumerateArray().Select(v => v.GetProperty("size").GetString()).ToList();
                Assert.Equal(["S", "M"], sizes);
            }

            // 2. Ürün: Aynı ad, slug verilmezse -2 eklenir
            using (var res = await client.PostAsJsonAsync("/api/workshop/products", firstPayload))
            {
                Assert.Equal(HttpStatusCode.Created, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                createdIds.Add(doc.RootElement.GetProperty("id").GetGuid());
                Assert.Equal($"{firstSlug}-2", doc.RootElement.GetProperty("slug").GetString());
            }

            // 3. Ürün: Çakışan slug açıkça verilirse 409
            var duplicateSlugPayload = new
            {
                categoryId = category.Id,
                name = "Başka Ürün",
                slug = firstSlug,
                description = (string?)null,
                price = 500m,
                garmentTemplateId = (Guid?)null,
                variants = new[] { new { size = "M", stockQuantity = 1 } },
                imageUrls = Array.Empty<string>()
            };

            using (var res = await client.PostAsJsonAsync("/api/workshop/products", duplicateSlugPayload))
            {
                Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                Assert.Equal("Catalog.SlugAlreadyExists", doc.RootElement.GetProperty("code").GetString());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (createdIds.Count > 0)
            {
                await db.Set<Product>().Where(p => createdIds.Contains(p.Id)).ExecuteDeleteAsync();
            }

            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task UpdateProduct_preserves_remaining_variant_ids_deletes_removed_and_keeps_image_order()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var category = Category.Create($"Kat-{suffix}", $"kat-{suffix}", 1, isActive: true).Value;
        var img1 = CreateStoredImage("products", $"p1-{suffix}.webp");
        var img2 = CreateStoredImage("products", $"p2-{suffix}.webp");
        Guid? createdId = null;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            Guid originalMId;
            string originalSlug;

            using (var createRes = await client.PostAsJsonAsync("/api/workshop/products", new
                   {
                       categoryId = category.Id,
                       name = $"Elbise {suffix}",
                       description = "İlk açıklama",
                       price = 900m,
                       garmentTemplateId = (Guid?)null,
                       variants = new[]
                       {
                           new { size = "S", stockQuantity = 2 },
                           new { size = "M", stockQuantity = 5 }
                       },
                       imageUrls = new[] { img1, img2 }
                   }))
            {
                Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
                using var doc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                createdId = root.GetProperty("id").GetGuid();
                originalSlug = root.GetProperty("slug").GetString()!;
                originalMId = root.GetProperty("variants").EnumerateArray()
                    .Single(v => v.GetProperty("size").GetString() == "M")
                    .GetProperty("id").GetGuid();
            }

            // S çıkarılır, M'nin stoğu güncellenir, L eklenir; görsel sırası ters çevrilir; slug boş → korunur.
            using (var updateRes = await client.PutAsJsonAsync($"/api/workshop/products/{createdId}", new
                   {
                       categoryId = category.Id,
                       name = $"Elbise Güncel {suffix}",
                       description = "Güncel açıklama",
                       price = 950.50m,
                       garmentTemplateId = (Guid?)null,
                       variants = new[]
                       {
                           new { size = "M", stockQuantity = 12 },
                           new { size = "L", stockQuantity = 3 }
                       },
                       imageUrls = new[] { img2, img1 }
                   }))
            {
                Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
                using var doc = JsonDocument.Parse(await updateRes.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                Assert.Equal(originalSlug, root.GetProperty("slug").GetString());

                var variants = root.GetProperty("variants").EnumerateArray().ToList();
                Assert.Equal(2, variants.Count);
                Assert.DoesNotContain(variants, v => v.GetProperty("size").GetString() == "S");

                var updatedM = variants.Single(v => v.GetProperty("size").GetString() == "M");
                Assert.Equal(originalMId, updatedM.GetProperty("id").GetGuid());
                Assert.Equal(12, updatedM.GetProperty("stockQuantity").GetInt32());

                var images = root.GetProperty("images").EnumerateArray().ToList();
                Assert.Equal([img2, img1], images.Select(i => i.GetProperty("url").GetString()).ToList());
                Assert.Equal([0, 1], images.Select(i => i.GetProperty("sortOrder").GetInt32()).ToList());
            }

            // Veritabanında da S bedeninin silindiğini doğrula.
            await using (var scope = appFactory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var variantSizes = await db.Set<Product>()
                    .AsNoTracking()
                    .Where(p => p.Id == createdId)
                    .SelectMany(p => p.Variants.Select(v => v.Size))
                    .ToListAsync();
                Assert.DoesNotContain("S", variantSizes);
                Assert.Contains("M", variantSizes);
                Assert.Contains("L", variantSizes);
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (createdId.HasValue)
            {
                await db.Set<Product>().Where(p => p.Id == createdId.Value).ExecuteDeleteAsync();
            }

            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task SetStatus_and_ListWorkshopProducts_include_inactive_products_and_filter_correctly()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var passiveCat = Category.Create($"PasifKat-{suffix}", $"pasifkat-{suffix}", 1, isActive: false).Value;
        Guid? productId = null;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(passiveCat);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            using (var createRes = await client.PostAsJsonAsync("/api/workshop/products", new
                   {
                       categoryId = passiveCat.Id,
                       name = $"Aranacak Ürün {suffix}",
                       description = (string?)null,
                       price = 450m,
                       garmentTemplateId = (Guid?)null,
                       variants = new[] { new { size = "M", stockQuantity = 1 } },
                       imageUrls = Array.Empty<string>()
                   }))
            {
                Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
                using var doc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
                productId = doc.RootElement.GetProperty("id").GetGuid();
            }

            // Pasifleştir
            using (var statusRes = await client.PatchAsJsonAsync(
                       $"/api/workshop/products/{productId}/status",
                       new { isActive = false }))
            {
                Assert.Equal(HttpStatusCode.NoContent, statusRes.StatusCode);
            }

            // Panel listesinde pasif kategorideki ürün isActive=false ile görünmeli, isActive=true ile görünmemeli.
            using (var listRes = await client.GetAsync($"/api/workshop/products?search={suffix}&isActive=false"))
            {
                Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
                using var doc = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync());
                var item = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
                Assert.Equal(productId, item.GetProperty("id").GetGuid());
                Assert.False(item.GetProperty("isActive").GetBoolean());
            }

            using (var activeListRes = await client.GetAsync($"/api/workshop/products?search={suffix}&isActive=true"))
            {
                Assert.Equal(HttpStatusCode.OK, activeListRes.StatusCode);
                using var doc = JsonDocument.Parse(await activeListRes.Content.ReadAsStringAsync());
                Assert.Empty(doc.RootElement.GetProperty("items").EnumerateArray());
            }

            // isActive verilmezse pasif kategorideki pasif ürün de listede görünür.
            using (var allListRes = await client.GetAsync($"/api/workshop/products?search={suffix}"))
            {
                Assert.Equal(HttpStatusCode.OK, allListRes.StatusCode);
                using var doc = JsonDocument.Parse(await allListRes.Content.ReadAsStringAsync());
                var item = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
                Assert.Equal(productId, item.GetProperty("id").GetGuid());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (productId.HasValue)
            {
                await db.Set<Product>().Where(p => p.Id == productId.Value).ExecuteDeleteAsync();
            }

            await db.Set<Category>().Where(c => c.Id == passiveCat.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task CreateProduct_returns_400_for_invalid_image_folder_missing_image_or_zero_price()
    {
        using var appFactory = CreateFactory();
        var fabricImage = CreateStoredImage("fabrics", "kumas.webp");

        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using var res = await client.PostAsJsonAsync("/api/workshop/products", new
        {
            categoryId = Guid.NewGuid(),
            name = "Test Ürün",
            description = (string?)null,
            price = 0m,
            garmentTemplateId = (Guid?)null,
            variants = new[] { new { size = "M", stockQuantity = 1 } },
            imageUrls = new[] { fabricImage }
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Contains("Kategori bulunamadı.", errors.GetProperty("categoryId").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("Fiyat 0'dan büyük olmalıdır.", errors.GetProperty("price").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("Görsel bulunamadı; yeniden yükleyin.", errors.GetProperty("imageUrls").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task CreateProduct_returns_400_with_turkish_errors_for_blank_name_missing_or_duplicate_sizes_negative_stock_and_missing_image()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var category = Category.Create($"DogrulamaKat-{suffix}", $"dogrulama-kat-{suffix}", 1, isActive: true).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            // 1. Boş ad, bedensiz ürün, products/ altında diskte olmayan görsel
            using (var res = await client.PostAsJsonAsync("/api/workshop/products", new
                   {
                       categoryId = category.Id,
                       name = "   ",
                       description = (string?)null,
                       price = 250m,
                       garmentTemplateId = (Guid?)null,
                       variants = Array.Empty<object>(),
                       imageUrls = new[] { "/uploads/products/olmayan-gorsel.webp" }
                   }))
            {
                Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var errors = doc.RootElement.GetProperty("errors");
                Assert.Contains(errors.GetProperty("name").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
                Assert.Contains(errors.GetProperty("variants").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
                Assert.Contains("Görsel bulunamadı; yeniden yükleyin.", errors.GetProperty("imageUrls").EnumerateArray().Select(e => e.GetString()));
            }

            // 2. Tekrarlanan beden ve negatif stok
            using (var res = await client.PostAsJsonAsync("/api/workshop/products", new
                   {
                       categoryId = category.Id,
                       name = "Geçerli Ad",
                       description = (string?)null,
                       price = 250m,
                       garmentTemplateId = (Guid?)null,
                       variants = new[]
                       {
                           new { size = "M", stockQuantity = -1 },
                           new { size = "m", stockQuantity = 2 }
                       },
                       imageUrls = Array.Empty<string>()
                   }))
            {
                Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var errors = doc.RootElement.GetProperty("errors");
                Assert.Contains(errors.GetProperty("variants").EnumerateArray().Select(e => e.GetString()), m => !string.IsNullOrWhiteSpace(m));
                Assert.Contains(
                    errors.EnumerateObject()
                        .Where(p => p.Name.StartsWith("variants", StringComparison.OrdinalIgnoreCase))
                        .SelectMany(p => p.Value.EnumerateArray().Select(e => e.GetString())),
                    m => m is not null && m.Contains("negatif", StringComparison.OrdinalIgnoreCase));
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task CreateProduct_returns_400_for_empty_category_and_more_than_eight_images()
    {
        using var appFactory = CreateFactory();
        var images = Enumerable.Range(1, 9)
            .Select(i => CreateStoredImage("products", $"gorsel-{i}.webp"))
            .ToArray();

        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using var res = await client.PostAsJsonAsync("/api/workshop/products", new
        {
            categoryId = Guid.Empty,
            name = "Test Ürün",
            description = (string?)null,
            price = 100m,
            garmentTemplateId = (Guid?)null,
            variants = new[] { new { size = "M", stockQuantity = 1 } },
            imageUrls = images
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Contains("Kategori seçilmelidir.", errors.GetProperty("categoryId").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("En fazla 8 görsel eklenebilir.", errors.GetProperty("imageUrls").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task WorkshopProduct_put_and_patch_return_404_for_missing_id()
    {
        using var appFactory = CreateFactory();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var category = Category.Create($"Kat404-{suffix}", $"kat404-{suffix}", 1, isActive: true).Value;

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.Set<Category>().Add(category);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = appFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

            // Olmayan id ile PUT → 404
            using (var putRes = await client.PutAsJsonAsync($"/api/workshop/products/{Guid.NewGuid()}", new
                   {
                       categoryId = category.Id,
                       name = "Olmayan Ürün",
                       description = (string?)null,
                       price = 300m,
                       garmentTemplateId = (Guid?)null,
                       variants = new[] { new { size = "M", stockQuantity = 1 } },
                       imageUrls = Array.Empty<string>()
                   }))
            {
                Assert.Equal(HttpStatusCode.NotFound, putRes.StatusCode);
                using var doc = JsonDocument.Parse(await putRes.Content.ReadAsStringAsync());
                Assert.Equal("Catalog.ProductNotFound", doc.RootElement.GetProperty("code").GetString());
            }

            // Olmayan id ile PATCH → 404
            using (var statusRes = await client.PatchAsJsonAsync(
                       $"/api/workshop/products/{Guid.NewGuid()}/status",
                       new { isActive = false }))
            {
                Assert.Equal(HttpStatusCode.NotFound, statusRes.StatusCode);
                using var doc = JsonDocument.Parse(await statusRes.Content.ReadAsStringAsync());
                Assert.Equal("Catalog.ProductNotFound", doc.RootElement.GetProperty("code").GetString());
            }
        }
        finally
        {
            await using var scope = appFactory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Set<Category>().Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }
}
