namespace EsraAtolye.Application.Catalog;

public sealed record StockDecreaseItem(Guid ProductVariantId, int Quantity);

public interface ICatalogStock
{
    /// <summary>Tüm satırlar için stok yeterliyse hepsini düşürür ve true döner; biri bile yetmezse hiçbirini değiştirmez.</summary>
    Task<bool> TryDecreaseAsync(
        IReadOnlyCollection<StockDecreaseItem> items,
        CancellationToken cancellationToken = default);
}
