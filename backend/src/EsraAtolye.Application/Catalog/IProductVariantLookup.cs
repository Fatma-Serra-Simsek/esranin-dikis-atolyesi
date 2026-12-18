namespace EsraAtolye.Application.Catalog;

public sealed record ProductVariantSnapshot(
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    string? ImageUrl,
    int StockQuantity,
    bool IsAvailable);

public interface IProductVariantLookup
{
    Task<IReadOnlyDictionary<Guid, ProductVariantSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken = default);
}
