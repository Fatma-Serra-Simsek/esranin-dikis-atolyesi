using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed record OrderItemDraft(
    OrderItemKind Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    string ProductName,
    string? Size,
    decimal UnitPrice,
    int Quantity);

public sealed class OrderItem : Entity<Guid>
{
    private OrderItem()
    {
    }

    private OrderItem(
        Guid id,
        Guid orderId,
        OrderItemKind kind,
        Guid? productVariantId,
        Guid? customOrderId,
        string productName,
        string? size,
        decimal unitPrice,
        int quantity) : base(id)
    {
        OrderId = orderId;
        Kind = kind;
        ProductVariantId = productVariantId;
        CustomOrderId = customOrderId;
        ProductName = productName;
        Size = size;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid OrderId { get; private set; }

    public OrderItemKind Kind { get; private set; }

    public Guid? ProductVariantId { get; private set; }

    public Guid? CustomOrderId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public string? Size { get; private set; }

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal => decimal.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero);

    internal static OrderItem FromDraft(Guid orderId, OrderItemDraft draft)
    {
        Guard.AgainstNullOrEmpty(orderId);
        Guard.AgainstNullOrEmpty(draft.ProductName);
        Guard.AgainstNegative(draft.UnitPrice);
        if (draft.Quantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Sipariş kalemi adedi en az 1 olmalıdır.");
        }

        if (draft.Kind == OrderItemKind.Product)
        {
            if (!draft.ProductVariantId.HasValue || draft.ProductVariantId.Value == Guid.Empty || draft.CustomOrderId.HasValue)
            {
                throw new ArgumentException("Hazır ürün kaleminde yalnızca ProductVariantId dolu olmalıdır.", nameof(draft));
            }
        }
        else if (!draft.CustomOrderId.HasValue || draft.CustomOrderId.Value == Guid.Empty || draft.ProductVariantId.HasValue)
        {
            throw new ArgumentException("Özel dikim kaleminde yalnızca CustomOrderId dolu olmalıdır.", nameof(draft));
        }

        return new OrderItem(
            Guid.NewGuid(),
            orderId,
            draft.Kind,
            draft.ProductVariantId,
            draft.CustomOrderId,
            draft.ProductName.Trim(),
            string.IsNullOrWhiteSpace(draft.Size) ? null : draft.Size.Trim(),
            decimal.Round(draft.UnitPrice, 2, MidpointRounding.AwayFromZero),
            draft.Quantity);
    }
}
