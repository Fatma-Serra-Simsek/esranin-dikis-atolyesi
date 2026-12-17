using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Storage;

/// <summary>Görselleri doğrulayan, yönünü düzelten, boyutlandıran ve WebP'ye çeviren işlemci arayüzü.</summary>
public interface IImageProcessor
{
    Task<Result<byte[]>> ProcessAsync(Stream content, CancellationToken cancellationToken = default);
}
