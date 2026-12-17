using EsraAtolye.Infrastructure.Common.Storage;

namespace EsraAtolye.IntegrationTests.Common.Storage;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        "esra-atolye-storage-tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("products")]
    [InlineData("fabrics")]
    public async Task SaveAsync_writes_file_with_server_generated_webp_name_and_ExistsAsync_finds_it(string folder)
    {
        var storage = new LocalFileStorage(_tempRoot);
        await using var content = new MemoryStream([1, 2, 3, 4]);

        var url = await storage.SaveAsync(folder, "orijinal.jpg", content);

        Assert.StartsWith($"/uploads/{folder}/", url, StringComparison.Ordinal);
        Assert.EndsWith(".webp", url, StringComparison.Ordinal);
        Assert.DoesNotContain("orijinal", url, StringComparison.Ordinal);
        Assert.True(await storage.ExistsAsync(url));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("other")]
    [InlineData("products/sub")]
    [InlineData("")]
    public async Task SaveAsync_rejects_invalid_or_traversal_folder(string folder)
    {
        var storage = new LocalFileStorage(_tempRoot);
        await using var content = new MemoryStream([1, 2, 3]);

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(folder, "test.webp", content));
    }

    [Theory]
    [InlineData("../evil.webp")]
    [InlineData("..\\evil.webp")]
    [InlineData("sub/evil.webp")]
    public async Task SaveAsync_rejects_traversal_file_name(string fileName)
    {
        var storage = new LocalFileStorage(_tempRoot);
        await using var content = new MemoryStream([1, 2, 3]);

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync("products", fileName, content));
    }

    [Theory]
    [InlineData("/uploads/products/../secret.txt")]
    [InlineData("/uploads/other/file.webp")]
    [InlineData("/static/products/file.webp")]
    [InlineData("/uploads/products/olmayan.webp")]
    [InlineData("")]
    public async Task ExistsAsync_returns_false_for_missing_or_traversal_urls(string url)
    {
        var storage = new LocalFileStorage(_tempRoot);

        Assert.False(await storage.ExistsAsync(url));
    }
}
