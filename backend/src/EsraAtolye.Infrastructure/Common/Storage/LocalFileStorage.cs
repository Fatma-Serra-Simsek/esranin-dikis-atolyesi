using EsraAtolye.Application.Common.Storage;

namespace EsraAtolye.Infrastructure.Common.Storage;

/// <summary>Görselleri yerel diskte Storage:LocalRoot altına kaydeden adapter.</summary>
public sealed class LocalFileStorage : IFileStorage
{
    private const string UploadsPrefix = "/uploads/";

    private static readonly HashSet<string> AllowedFolders = new(StringComparer.Ordinal)
    {
        "products",
        "fabrics"
    };

    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private readonly string _rootPath;
    private readonly string _rootWithSeparator;

    public LocalFileStorage(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Depolama kök klasörü boş olamaz.", nameof(rootPath));
        }

        _rootPath = Path.GetFullPath(rootPath);
        _rootWithSeparator = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;
    }

    public async Task<string> SaveAsync(
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        ValidateFolder(folder);
        ValidateFileName(fileName);

        var generatedFileName = $"{Guid.NewGuid():N}.webp";
        var targetDirectory = Path.GetFullPath(Path.Combine(_rootPath, folder));
        EnsureInsideRoot(targetDirectory, nameof(folder));

        var fullPath = Path.GetFullPath(Path.Combine(targetDirectory, generatedFileName));
        EnsureInsideRoot(fullPath, nameof(fileName));

        Directory.CreateDirectory(targetDirectory);

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);

        return $"{UploadsPrefix}{folder}/{generatedFileName}";
    }

    public Task<bool> ExistsAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(UploadsPrefix, StringComparison.Ordinal))
        {
            return Task.FromResult(false);
        }

        var relative = url[UploadsPrefix.Length..];
        if (relative.Contains("..", StringComparison.Ordinal) || relative.Contains('\\'))
        {
            return Task.FromResult(false);
        }

        var segments = relative.Split('/', StringSplitOptions.None);
        if (segments.Length != 2 || !AllowedFolders.Contains(segments[0]) || string.IsNullOrWhiteSpace(segments[1]))
        {
            return Task.FromResult(false);
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, segments[0], segments[1]));
        if (!IsInsideRoot(fullPath))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(File.Exists(fullPath));
    }

    private static void ValidateFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !AllowedFolders.Contains(folder))
        {
            throw new ArgumentException("Klasör yalnızca 'products' veya 'fabrics' olabilir.", nameof(folder));
        }
    }

    private static void ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        if (fileName.Contains("..", StringComparison.Ordinal)
            || fileName.Contains('/')
            || fileName.Contains('\\')
            || Path.IsPathRooted(fileName))
        {
            throw new ArgumentException("Dosya adı kök dışına çıkan yol içeremez.", nameof(fileName));
        }
    }

    private void EnsureInsideRoot(string fullPath, string paramName)
    {
        if (!IsInsideRoot(fullPath))
        {
            throw new ArgumentException("Hedef yol depolama kök klasörünün dışına çıkamaz.", paramName);
        }
    }

    private bool IsInsideRoot(string fullPath) =>
        fullPath.StartsWith(_rootWithSeparator, PathComparison);
}
