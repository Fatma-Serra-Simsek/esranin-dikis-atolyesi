using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class ProductVariant : Entity<Guid>
{
    private ProductVariant()
    {
    }

    internal ProductVariant(Guid id, Guid productId, string size, int stockQuantity) : base(id)
    {
        ProductId = productId;
        Size = size;
        StockQuantity = stockQuantity;
    }

    public Guid ProductId { get; private set; }

    public string Size { get; private set; } = string.Empty;

    public int StockQuantity { get; private set; }

    internal void UpdateStock(int stockQuantity)
    {
        StockQuantity = stockQuantity;
    }

    public Result DecreaseStock(int quantity)
    {
        Guard.AgainstOutOfRange(quantity, 1, int.MaxValue);

        if (quantity > StockQuantity)
        {
            return Result.Failure(CatalogErrors.InsufficientStock);
        }

        StockQuantity -= quantity;
        return Result.Success();
    }

    /// <summary>İptal edilen hazır ürün siparişinin stoğu geri eklenir (g7-03).</summary>
    public void IncreaseStock(int quantity)
    {
        Guard.AgainstOutOfRange(quantity, 1, int.MaxValue);
        StockQuantity += quantity;
    }
}
