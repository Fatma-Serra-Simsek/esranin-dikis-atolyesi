using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Cart;

public sealed class CartItem : Entity<Guid>
{
    private CartItem()
    {
    }

    private CartItem(
        Guid id,
        Guid cartId,
        CartItemKind kind,
        Guid? productVariantId,
        Guid? customOrderId,
        int quantity) : base(id)
    {
        CartId = cartId;
        Kind = kind;
        ProductVariantId = productVariantId;
        CustomOrderId = customOrderId;
        Quantity = quantity;
    }

    public Guid CartId { get; private set; }

    public CartItemKind Kind { get; private set; }

    /// <summary>Catalog.product_variants.id bağı; veritabanında FK yoktur.</summary>
    public Guid? ProductVariantId { get; private set; }

    /// <summary>Tailoring.custom_orders.id bağı; veritabanında FK yoktur.</summary>
    public Guid? CustomOrderId { get; private set; }

    public int Quantity { get; private set; }

    internal static CartItem CreateProduct(Guid cartId, Guid productVariantId, int quantity)
    {
        Guard.AgainstNullOrEmpty(cartId);
        Guard.AgainstNullOrEmpty(productVariantId);
        return new CartItem(Guid.NewGuid(), cartId, CartItemKind.Product, productVariantId, null, quantity);
    }

    internal static CartItem CreateCustomOrder(Guid cartId, Guid customOrderId)
    {
        Guard.AgainstNullOrEmpty(cartId);
        Guard.AgainstNullOrEmpty(customOrderId);
        return new CartItem(Guid.NewGuid(), cartId, CartItemKind.CustomOrder, null, customOrderId, 1);
    }

    internal void SetQuantity(int quantity)
    {
        Quantity = quantity;
    }
}
