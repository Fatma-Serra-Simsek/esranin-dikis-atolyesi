using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using SkiaSharp;

namespace EsraAtolye.Infrastructure.Common.Storage;

/// <summary>SkiaSharp ile görsel doğrulama, EXIF yön düzeltme, boyutlandırma ve WebP kodlama.</summary>
public sealed class SkiaSharpImageProcessor : IImageProcessor
{
    public const int MaxDimension = 1600;
    public const int WebpQuality = 80;

    /// <summary>Çözülmeden önce reddedilen en büyük piksel sayısı (40 megapiksel; bellek koruması).</summary>
    public const long MaxPixels = 40_000_000;

    public async Task<Result<byte[]>> ProcessAsync(Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0)
        {
            return Result.Failure<byte[]>(CatalogErrors.InvalidImage);
        }

        using var data = SKData.CreateCopy(buffer.GetBuffer(), (ulong)buffer.Length);
        using var codec = SKCodec.Create(data);
        if (codec is null || !IsSupportedFormat(codec.EncodedFormat))
        {
            return Result.Failure<byte[]>(CatalogErrors.InvalidImage);
        }

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0)
        {
            return Result.Failure<byte[]>(CatalogErrors.InvalidImage);
        }

        if ((long)info.Width * info.Height > MaxPixels)
        {
            return Result.Failure<byte[]>(CatalogErrors.ImageResolutionTooHigh);
        }

        var origin = codec.EncodedOrigin;
        using var decoded = SKBitmap.Decode(codec);
        if (decoded is null || decoded.Width <= 0 || decoded.Height <= 0)
        {
            return Result.Failure<byte[]>(CatalogErrors.InvalidImage);
        }

        using var oriented = ApplyOrientation(decoded, origin);
        using var resized = ResizeIfNeeded(oriented, MaxDimension);
        using var image = SKImage.FromBitmap(resized);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        if (encoded is null)
        {
            return Result.Failure<byte[]>(CatalogErrors.InvalidImage);
        }

        return Result.Success(encoded.ToArray());
    }

    private static bool IsSupportedFormat(SKEncodedImageFormat format) =>
        format is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp;

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.Default or SKEncodedOrigin.TopLeft)
        {
            return source.Copy();
        }

        var swapsDimensions = origin is
            SKEncodedOrigin.LeftTop or
            SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or
            SKEncodedOrigin.LeftBottom;

        var width = swapsDimensions ? source.Height : source.Width;
        var height = swapsDimensions ? source.Width : source.Height;

        var info = new SKImageInfo(width, height, source.ColorType, source.AlphaType, source.ColorSpace);
        var target = new SKBitmap(info);
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Scale(-1, 1);
                canvas.Translate(-source.Width, 0);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.RotateDegrees(180);
                canvas.Translate(-source.Width, -source.Height);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Scale(1, -1);
                canvas.Translate(0, -source.Height);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(90);
                canvas.Translate(0, 0);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(source.Height, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(source.Height, source.Width);
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(270);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, source.Width);
                canvas.RotateDegrees(270);
                break;
        }

        using var sourceImage = SKImage.FromBitmap(source);
        canvas.DrawImage(sourceImage, 0, 0, SKSamplingOptions.Default);
        canvas.Flush();
        return target;
    }

    private static SKBitmap ResizeIfNeeded(SKBitmap source, int maxDimension)
    {
        var longest = Math.Max(source.Width, source.Height);
        if (longest <= maxDimension)
        {
            return source.Copy();
        }

        var scale = (double)maxDimension / longest;
        var newWidth = Math.Max(1, (int)Math.Round(source.Width * scale));
        var newHeight = Math.Max(1, (int)Math.Round(source.Height * scale));

        var info = new SKImageInfo(newWidth, newHeight, source.ColorType, source.AlphaType, source.ColorSpace);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        return source.Resize(info, sampling) ?? source.Copy();
    }
}
