using System.Text;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Storage;
using SkiaSharp;

namespace EsraAtolye.IntegrationTests.Common.Storage;

public sealed class SkiaSharpImageProcessorTests
{
    private readonly SkiaSharpImageProcessor _processor = new();

    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public async Task ProcessAsync_converts_supported_formats_to_webp(SKEncodedImageFormat format)
    {
        var bytes = CreateSampleImage(120, 80, format);
        await using var stream = new MemoryStream(bytes);

        var result = await _processor.ProcessAsync(stream);

        Assert.True(result.IsSuccess);
        using var codec = SKCodec.Create(new MemoryStream(result.Value));
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(120, codec.Info.Width);
        Assert.Equal(80, codec.Info.Height);
    }

    [Fact]
    public async Task ProcessAsync_resizes_images_larger_than_1600px_and_does_not_upscale_small_images()
    {
        var largeBytes = CreateSampleImage(2400, 1200, SKEncodedImageFormat.Png);
        await using var largeStream = new MemoryStream(largeBytes);
        var largeResult = await _processor.ProcessAsync(largeStream);

        Assert.True(largeResult.IsSuccess);
        using var largeCodec = SKCodec.Create(new MemoryStream(largeResult.Value));
        Assert.NotNull(largeCodec);
        Assert.Equal(1600, largeCodec.Info.Width);
        Assert.Equal(800, largeCodec.Info.Height);

        var smallBytes = CreateSampleImage(300, 200, SKEncodedImageFormat.Png);
        await using var smallStream = new MemoryStream(smallBytes);
        var smallResult = await _processor.ProcessAsync(smallStream);

        Assert.True(smallResult.IsSuccess);
        using var smallCodec = SKCodec.Create(new MemoryStream(smallResult.Value));
        Assert.NotNull(smallCodec);
        Assert.Equal(300, smallCodec.Info.Width);
        Assert.Equal(200, smallCodec.Info.Height);
    }

    [Fact]
    public async Task ProcessAsync_applies_exif_orientation_6_and_strips_exif_metadata()
    {
        // 120x60 yatay JPEG + EXIF Orientation=6 (90° saat yönünde) → 60x120 dik WebP olmalı.
        var jpegWithExif = InjectExifOrientation(CreateSampleImage(120, 60, SKEncodedImageFormat.Jpeg), orientation: 6);
        await using var stream = new MemoryStream(jpegWithExif);

        var result = await _processor.ProcessAsync(stream);

        Assert.True(result.IsSuccess);
        using var codec = SKCodec.Create(new MemoryStream(result.Value));
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(60, codec.Info.Width);
        Assert.Equal(120, codec.Info.Height);
        Assert.Equal(SKEncodedOrigin.TopLeft, codec.EncodedOrigin);
        // EXIF chunk ("EXIF") çıktı WebP dosyasında olmamalı.
        Assert.DoesNotContain("EXIF", Encoding.ASCII.GetString(result.Value), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessAsync_rejects_non_image_content()
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("bu bir görsel değil"));

        var result = await _processor.ProcessAsync(stream);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidImage.Code, result.Error.Code);
    }

    private static byte[] CreateSampleImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    /// <summary>JPEG SOI (FF D8) sonrasına minimal APP1 EXIF Orientation etiketi ekler.</summary>
    private static byte[] InjectExifOrientation(byte[] jpegBytes, ushort orientation)
    {
        // Little-endian TIFF header + 1 IFD entry (tag 0x0112 Orientation, SHORT, count 1, value = orientation)
        var exifPayload = new byte[]
        {
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
            (byte)'I', (byte)'I', 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
            0x01, 0x00,
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00,
            (byte)(orientation & 0xFF), (byte)((orientation >> 8) & 0xFF), 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        };

        var segmentLength = exifPayload.Length + 2;
        using var output = new MemoryStream();
        output.Write(jpegBytes, 0, 2); // FF D8
        output.WriteByte(0xFF);
        output.WriteByte(0xE1); // APP1
        output.WriteByte((byte)((segmentLength >> 8) & 0xFF));
        output.WriteByte((byte)(segmentLength & 0xFF));
        output.Write(exifPayload, 0, exifPayload.Length);
        output.Write(jpegBytes, 2, jpegBytes.Length - 2);
        return output.ToArray();
    }
}
