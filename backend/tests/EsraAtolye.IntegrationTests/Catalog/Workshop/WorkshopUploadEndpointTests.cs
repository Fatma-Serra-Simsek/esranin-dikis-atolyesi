using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.IntegrationTests.Common;
using EsraAtolye.IntegrationTests.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SkiaSharp;

namespace EsraAtolye.IntegrationTests.Catalog.Workshop;

public sealed class WorkshopUploadEndpointTests(AuthorizationFixture authFixture)
    : IClassFixture<AuthorizationFixture>, IDisposable
{
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        "esra-atolye-upload-tests",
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

    [Fact]
    public async Task Upload_valid_png_returns_201_and_uploaded_webp_is_served()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var pngBytes = CreatePng(64, 64);
        using var form = BuildMultipart(pngBytes, "urun.png", "image/png", "Product");

        using var uploadResponse = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        using var doc = JsonDocument.Parse(await uploadResponse.Content.ReadAsStringAsync());
        var url = doc.RootElement.GetProperty("url").GetString();
        Assert.NotNull(url);
        Assert.StartsWith("/uploads/products/", url, StringComparison.Ordinal);
        Assert.EndsWith(".webp", url, StringComparison.Ordinal);

        // Dönen adres statik dosya sunucusundan açılıyor olmalı.
        using var getResponse = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal("image/webp", getResponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Upload_text_file_named_jpg_returns_400_InvalidImage()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var fakeJpg = Encoding.UTF8.GetBytes("bu bir metin dosyasidir");
        using var form = BuildMultipart(fakeJpg, "sahte.jpg", "image/jpeg", "Fabric");

        using var response = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Catalog.InvalidImage", doc.RootElement.GetProperty("code").GetString());
        Assert.Equal("Yalnızca JPEG, PNG ya da WebP görsel yüklenebilir.", doc.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Upload_file_over_5mb_returns_400_ImageTooLarge()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var over5Mb = new byte[(5 * 1024 * 1024) + 1024];
        using var form = BuildMultipart(over5Mb, "buyuk.png", "image/png", "Product");

        using var response = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Catalog.ImageTooLarge", doc.RootElement.GetProperty("code").GetString());
        Assert.Equal("Görsel en fazla 5 MB olabilir.", doc.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Upload_request_over_6mb_returns_413()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var over6Mb = new byte[(6 * 1024 * 1024) + 64 * 1024];
        using var form = BuildMultipart(over6Mb, "cok-buyuk.png", "image/png", "Product");

        using var response = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Upload_returns_400_for_missing_file_or_invalid_target()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Other"), "target");

        using var response = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("file", out _));
        Assert.True(errors.TryGetProperty("target", out _));
    }

    [Fact]
    public async Task Upload_returns_403_for_customer_and_401_without_token()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using (var anonForm = BuildMultipart(CreatePng(16, 16), "a.png", "image/png", "Product"))
        using (var anonRes = await client.PostAsync("/api/workshop/uploads", anonForm))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);
        }

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Customer));
        using (var customerForm = BuildMultipart(CreatePng(16, 16), "a.png", "image/png", "Product"))
        using (var customerRes = await client.PostAsync("/api/workshop/uploads", customerForm))
        {
            Assert.Equal(HttpStatusCode.Forbidden, customerRes.StatusCode);
        }
    }

    private static MultipartFormDataContent BuildMultipart(byte[] content, string fileName, string contentType, string target)
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
        form.Add(new StringContent(target), "target");
        return form;
    }

    private static byte[] CreatePng(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }
}
