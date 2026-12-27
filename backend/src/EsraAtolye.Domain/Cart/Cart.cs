using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Cart;

public sealed class Cart : AggregateRoot<Guid>
{
    public const int MinQuantity = 1;
    public const int MaxQuantity = 10;

    private readonly List<CartItem> _items = [];

    private Cart()
    {
    }

    private Cart(Guid id, Guid? userId, string? guestToken, DateTimeOffset updatedAt) : base(id)
    {
        UserId = userId;
        GuestToken = guestToken;
        UpdatedAt = updatedAt;
    }

    /// <summary>Identity.users.id bağı; misafir sepetinde boş.</summary>
    public Guid? UserId { get; private set; }

    public string? GuestToken { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items;

    public static Cart CreateForUser(Guid userId, DateTimeOffset now, Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(userId);
        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return new Cart(entityId, userId, null, now);
    }

    public static Cart CreateForGuest(string guestToken, DateTimeOffset now, Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(guestToken);
        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return new Cart(entityId, null, guestToken.Trim(), now);
    }

    public Result AddItem(Guid productVariantId, int quantity, int availableStock, DateTimeOffset now)
    {
        Guard.AgainstNullOrEmpty(productVariantId);

        if (quantity < MinQuantity)
        {
            return Result.Failure(CartErrors.QuantityTooLow);
        }

        if (quantity > MaxQuantity)
        {
            return Result.Failure(CartErrors.QuantityTooHigh);
        }

        var existing = _items.FirstOrDefault(i =>
            i.Kind == CartItemKind.Product && i.ProductVariantId == productVariantId);

        var targetQuantity = existing is null ? quantity : existing.Quantity + quantity;
        if (targetQuantity > MaxQuantity)
        {
            return Result.Failure(CartErrors.QuantityTooHigh);
        }

        if (targetQuantity > availableStock)
        {
            return Result.Failure(CartErrors.InsufficientStock(Math.Max(0, availableStock)));
        }

        if (existing is not null)
        {
            existing.SetQuantity(targetQuantity);
        }
        else
        {
            _items.Add(CartItem.CreateProduct(Id, productVariantId, targetQuantity));
        }

        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Onaylanan özel siparişi sepete ekler (adet 1; g7-02). Aynı özel sipariş iki kez eklenemez.</summary>
    public Result AddCustomOrder(Guid customOrderId, DateTimeOffset now)
    {
        Guard.AgainstNullOrEmpty(customOrderId);

        if (_items.Any(i => i.Kind == CartItemKind.CustomOrder && i.CustomOrderId == customOrderId))
        {
            return Result.Failure(CartErrors.CustomOrderAlreadyInCart);
        }

        _items.Add(CartItem.CreateCustomOrder(Id, customOrderId));
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Artık satın alınamayan özel dikim satırlarını sepetten düşürür (G5'teki satıştan kalkan ürün kuralı gibi).</summary>
    public bool RemoveUnavailableCustomOrderItems(IReadOnlySet<Guid> unavailableCustomOrderIds, DateTimeOffset now)
    {
        if (unavailableCustomOrderIds.Count == 0)
        {
            return false;
        }

        var removedCount = _items.RemoveAll(i =>
            i.Kind == CartItemKind.CustomOrder
            && i.CustomOrderId.HasValue
            && unavailableCustomOrderIds.Contains(i.CustomOrderId.Value));

        if (removedCount > 0)
        {
            UpdatedAt = now;
            return true;
        }

        return false;
    }

    public Result UpdateQuantity(Guid itemId, int quantity, int availableStock, DateTimeOffset now)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return Result.Failure(CartErrors.ItemNotFound);
        }

        if (quantity < MinQuantity)
        {
            return Result.Failure(CartErrors.QuantityTooLow);
        }

        if (quantity > MaxQuantity)
        {
            return Result.Failure(CartErrors.QuantityTooHigh);
        }

        if (quantity > availableStock)
        {
            return Result.Failure(CartErrors.InsufficientStock(Math.Max(0, availableStock)));
        }

        item.SetQuantity(quantity);
        UpdatedAt = now;
        return Result.Success();
    }

    public Result RemoveItem(Guid itemId, DateTimeOffset now)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return Result.Failure(CartErrors.ItemNotFound);
        }

        _items.Remove(item);
        UpdatedAt = now;
        return Result.Success();
    }

    public bool RemoveUnavailableProductItems(IReadOnlySet<Guid> unavailableVariantIds, DateTimeOffset now)
    {
        if (unavailableVariantIds.Count == 0)
        {
            return false;
        }

        var removedCount = _items.RemoveAll(i =>
            i.Kind == CartItemKind.Product
            && i.ProductVariantId.HasValue
            && unavailableVariantIds.Contains(i.ProductVariantId.Value));

        if (removedCount > 0)
        {
            UpdatedAt = now;
            return true;
        }

        return false;
    }

    public void MergeFrom(Cart guestCart, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(guestCart);

        foreach (var guestItem in guestCart.Items)
        {
            if (guestItem.Kind == CartItemKind.Product && guestItem.ProductVariantId.HasValue)
            {
                var variantId = guestItem.ProductVariantId.Value;
                var existing = _items.FirstOrDefault(i =>
                    i.Kind == CartItemKind.Product && i.ProductVariantId == variantId);

                if (existing is not null)
                {
                    existing.SetQuantity(Math.Min(MaxQuantity, existing.Quantity + guestItem.Quantity));
                }
                else
                {
                    _items.Add(CartItem.CreateProduct(Id, variantId, Math.Min(MaxQuantity, guestItem.Quantity)));
                }
            }
            else if (guestItem.Kind == CartItemKind.CustomOrder && guestItem.CustomOrderId.HasValue)
            {
                var customOrderId = guestItem.CustomOrderId.Value;
                var exists = _items.Any(i =>
                    i.Kind == CartItemKind.CustomOrder && i.CustomOrderId == customOrderId);
                if (!exists)
                {
                    _items.Add(CartItem.CreateCustomOrder(Id, customOrderId));
                }
            }
        }

        UpdatedAt = now;
    }

    public void Clear(DateTimeOffset now)
    {
        _items.Clear();
        UpdatedAt = now;
    }
}
