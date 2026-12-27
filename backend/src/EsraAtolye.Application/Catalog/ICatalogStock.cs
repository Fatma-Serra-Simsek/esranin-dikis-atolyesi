namespace EsraAtolye.Application.Catalog;

public sealed record StockDecreaseItem(Guid ProductVariantId, int Quantity);

public interface ICatalogStock
{
    /// <summary>Tüm satırlar için stok yeterliyse hepsini düşürür ve true döner; biri bile yetmezse hiçbirini değiştirmez.</summary>
    Task<bool> TryDecreaseAsync(
        IReadOnlyCollection<StockDecreaseItem> items,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// TryDecreaseAsync'in tersi (g7-03): iptal edilen kalemlerin stoğunu geri ekler. Silinmiş varyant atlanır.
    /// Değişiklik çağıranın SaveChanges'ıyla (xmin ile) kaydedilir.
    /// </summary>
    Task IncreaseAsync(
        IReadOnlyCollection<StockDecreaseItem> items,
        CancellationToken cancellationToken = default);
}
