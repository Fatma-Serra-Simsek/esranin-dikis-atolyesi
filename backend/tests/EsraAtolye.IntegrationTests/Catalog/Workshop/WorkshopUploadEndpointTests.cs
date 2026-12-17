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

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, "urun.jpg", "image/jpeg")]
    [InlineData(SKEncodedImageFormat.Png, "urun.png", "image/png")]
    [InlineData(SKEncodedImageFormat.Webp, "urun.webp", "image/webp")]
    public async Task Upload_valid_image_formats_return_201_and_uploaded_webp_is_served(
        SKEncodedImageFormat format,
        string fileName,
        string contentType)
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var imageBytes = CreateImage(64, 64, format);
        using var form = BuildMultipart(imageBytes, fileName, contentType, "Product");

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
    public async Task Upload_exif_orientation_6_sample_applies_orientation_and_strips_exif()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var samplePath = Path.Combine(
            AppContext.BaseDirectory,
            "Catalog",
            "Workshop",
            "TestData",
            "exif-orientation-6.jpg");
        var sampleBytes = await File.ReadAllBytesAsync(samplePath);
        using var form = BuildMultipart(sampleBytes, "ornek-exif.jpg", "image/jpeg", "Product");

        using var uploadResponse = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        using var doc = JsonDocument.Parse(await uploadResponse.Content.ReadAsStringAsync());
        var url = doc.RootElement.GetProperty("url").GetString()!;

        using var getResponse = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var webpBytes = await getResponse.Content.ReadAsByteArrayAsync();

        // 80x40 yatay JPEG + EXIF Orientation=6 → 40x80 dikey WebP olmalı.
        using var codec = SKCodec.Create(new MemoryStream(webpBytes));
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(40, codec.Info.Width);
        Assert.Equal(80, codec.Info.Height);
        Assert.Equal(SKEncodedOrigin.TopLeft, codec.EncodedOrigin);

        // Örneğin üst yarısı mercan, alt yarısı mavi. Saat yönünde 90° (yön 6) döndürülünce
        // üst kenar sağa gelir: sağ yarı mercan, sol yarı mavi olmalı. Ters yöne (yön 8)
        // döndürülseydi renkler yer değiştirirdi; boyut kontrolü bunu yakalayamaz.
        using var bitmap = SKBitmap.Decode(webpBytes);
        Assert.NotNull(bitmap);
        AssertColorNear(new SKColor(255, 127, 80), bitmap.GetPixel(30, 40), "sağ yarı (mercan)");
        AssertColorNear(new SKColor(70, 130, 180), bitmap.GetPixel(10, 40), "sol yarı (mavi)");

        var ascii = Encoding.ASCII.GetString(webpBytes);
        Assert.DoesNotContain("EXIF", ascii, StringComparison.Ordinal);
        Assert.DoesNotContain("SyntheticCam", ascii, StringComparison.Ordinal);
        Assert.DoesNotContain("EsraAtolyeTest", ascii, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upload_2000px_wide_image_resizes_to_1600px()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        var largePng = CreateImage(2000, 1000, SKEncodedImageFormat.Png);
        using var form = BuildMultipart(largePng, "genis.png", "image/png", "Fabric");

        using var uploadResponse = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        using var doc = JsonDocument.Parse(await uploadResponse.Content.ReadAsStringAsync());
        var url = doc.RootElement.GetProperty("url").GetString()!;
        Assert.StartsWith("/uploads/fabrics/", url, StringComparison.Ordinal);

        using var getResponse = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var webpBytes = await getResponse.Content.ReadAsByteArrayAsync();

        using var codec = SKCodec.Create(new MemoryStream(webpBytes));
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(1600, codec.Info.Width);
        Assert.Equal(800, codec.Info.Height);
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

        var fiveAndHalfMb = new byte[(5 * 1024 * 1024) + (512 * 1024)];
        using var form = BuildMultipart(fiveAndHalfMb, "buyuk.png", "image/png", "Product");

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

        var sevenMb = new byte[7 * 1024 * 1024];
        using var form = BuildMultipart(sevenMb, "cok-buyuk.png", "image/png", "Product");

        using var response = await client.PostAsync("/api/workshop/uploads", form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Upload_returns_400_for_missing_file_or_empty_or_invalid_target()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authFixture.TokenFor(Roles.Workshop));

        using (var invalidForm = new MultipartFormDataContent())
        {
            invalidForm.Add(new StringContent("Other"), "target");
            using var response = await client.PostAsync("/api/workshop/uploads", invalidForm);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var errors = doc.RootElement.GetProperty("errors");
            Assert.True(errors.TryGetProperty("file", out _));
            Assert.True(errors.TryGetProperty("target", out _));
        }

        using (var emptyTargetForm = BuildMultipart(CreateImage(16, 16, SKEncodedImageFormat.Png), "a.png", "image/png", ""))
        using (var emptyTargetRes = await client.PostAsync("/api/workshop/uploads", emptyTargetForm))
        {
            Assert.Equal(HttpStatusCode.BadRequest, emptyTargetRes.StatusCode);
            using var doc = JsonDocument.Parse(await emptyTargetRes.Content.ReadAsStringAsync());
            var errors = doc.RootElement.GetProperty("errors");
            Assert.True(errors.TryGetProperty("target", out _));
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

    private static void AssertColorNear(SKColor expected, SKColor actual, string where)
    {
        // JPEG ve WebP kaybı için kanal başına ±30 tolerans.
        const int tolerance = 30;
        var near = Math.Abs(expected.Red - actual.Red) <= tolerance
            && Math.Abs(expected.Green - actual.Green) <= tolerance
            && Math.Abs(expected.Blue - actual.Blue) <= tolerance;
        Assert.True(near, $"{where}: {expected} bekleniyordu, {actual} bulundu.");
    }

    private static byte[] CreateImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }
}
