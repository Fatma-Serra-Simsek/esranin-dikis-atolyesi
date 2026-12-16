using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class ProductImage : Entity<Guid>
{
    private ProductImage()
    {
    }

    internal ProductImage(Guid id, Guid productId, string url, int sortOrder) : base(id)
    {
        ProductId = productId;
        Url = url;
        SortOrder = sortOrder;
    }

    public Guid ProductId { get; private set; }

    public string Url { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }
}
