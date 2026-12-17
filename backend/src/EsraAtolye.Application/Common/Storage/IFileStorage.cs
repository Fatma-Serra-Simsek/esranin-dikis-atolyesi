namespace EsraAtolye.Application.Common.Storage;

/// <summary>Yüklenen görseller için dosya depolama arayüzü (Adapter deseni).</summary>
public interface IFileStorage
{
    /// <summary>
    /// Dosyayı belirtilen klasöre kaydeder ve genel erişim adresini (/uploads/...) döner.
    /// Dosya adı sunucuda üretilir; <paramref name="fileName"/> yalnızca bilgi amaçlıdır ve yola katılmaz.
    /// </summary>
    Task<string> SaveAsync(
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default);

    /// <summary>Verilen /uploads/... adresindeki dosyanın depolamada var olup olmadığını kontrol eder.</summary>
    Task<bool> ExistsAsync(string url, CancellationToken cancellationToken = default);
}
