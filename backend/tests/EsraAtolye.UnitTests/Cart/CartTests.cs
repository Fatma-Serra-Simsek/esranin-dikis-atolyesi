using EsraAtolye.Domain.Cart;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.UnitTests.Cart;

public sealed class CartTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AddItem_merges_quantity_for_same_variant()
    {
        var cart = CartEntity.CreateForGuest("g_test", Now);
        var variantId = Guid.NewGuid();

        var first = cart.AddItem(variantId, 2, availableStock: 10, Now);
        var second = cart.AddItem(variantId, 3, availableStock: 10, Now.AddMinutes(1));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        var item = Assert.Single(cart.Items);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(CartItemKind.Product, item.Kind);
        Assert.Equal(variantId, item.ProductVariantId);
        Assert.Null(item.CustomOrderId);
    }

    [Fact]
    public void AddItem_rejects_quantity_below_one_or_above_ten()
    {
        var cart = CartEntity.CreateForGuest("g_test", Now);
        var variantId = Guid.NewGuid();

        var zero = cart.AddItem(variantId, 0, availableStock: 20, Now);
        var eleven = cart.AddItem(variantId, 11, availableStock: 20, Now);

        Assert.True(zero.IsFailure);
        Assert.Equal("Cart.QuantityOutOfRange", zero.Error.Code);

        Assert.True(eleven.IsFailure);
        Assert.Equal("Cart.QuantityOutOfRange", eleven.Error.Code);
        Assert.Equal("Bir üründen en fazla 10 adet ekleyebilirsiniz.", eleven.Error.Message);
    }

    [Fact]
    public void AddItem_rejects_when_combined_quantity_exceeds_ten()
    {
        var cart = CartEntity.CreateForGuest("g_test", Now);
        var variantId = Guid.NewGuid();

        Assert.True(cart.AddItem(variantId, 8, availableStock: 20, Now).IsSuccess);
        var overflow = cart.AddItem(variantId, 5, availableStock: 20, Now);

        Assert.True(overflow.IsFailure);
        Assert.Equal("Cart.QuantityOutOfRange", overflow.Error.Code);
        Assert.Equal("Bir üründen en fazla 10 adet ekleyebilirsiniz.", overflow.Error.Message);
    }

    [Fact]
    public void AddItem_rejects_when_exceeding_available_stock()
    {
        var cart = CartEntity.CreateForGuest("g_test", Now);
        var variantId = Guid.NewGuid();

        var result = cart.AddItem(variantId, 4, availableStock: 3, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Cart.InsufficientStock", result.Error.Code);
        Assert.Equal("Bu bedenden en fazla 3 adet alabilirsiniz.", result.Error.Message);
    }

    [Fact]
    public void MergeFrom_combines_quantities_and_caps_at_ten()
    {
        var userCart = CartEntity.CreateForUser(Guid.NewGuid(), Now);
        var guestCart = CartEntity.CreateForGuest("g_guest", Now);
        var sharedVariant = Guid.NewGuid();
        var guestOnlyVariant = Guid.NewGuid();

        Assert.True(userCart.AddItem(sharedVariant, 7, availableStock: 20, Now).IsSuccess);
        Assert.True(guestCart.AddItem(sharedVariant, 6, availableStock: 20, Now).IsSuccess);
        Assert.True(guestCart.AddItem(guestOnlyVariant, 2, availableStock: 20, Now).IsSuccess);

        userCart.MergeFrom(guestCart, Now.AddMinutes(5));

        Assert.Equal(2, userCart.Items.Count);
        Assert.Equal(10, userCart.Items.Single(i => i.ProductVariantId == sharedVariant).Quantity);
        Assert.Equal(2, userCart.Items.Single(i => i.ProductVariantId == guestOnlyVariant).Quantity);
    }

    [Fact]
    public void UpdateQuantity_and_RemoveItem_work_and_reject_unknown_item()
    {
        var cart = CartEntity.CreateForUser(Guid.NewGuid(), Now);
        var variantId = Guid.NewGuid();
        Assert.True(cart.AddItem(variantId, 2, availableStock: 5, Now).IsSuccess);
        var itemId = cart.Items.Single().Id;

        Assert.True(cart.UpdateQuantity(itemId, 4, availableStock: 5, Now).IsSuccess);
        Assert.Equal(4, cart.Items.Single().Quantity);

        var unknownUpdate = cart.UpdateQuantity(Guid.NewGuid(), 1, availableStock: 5, Now);
        Assert.True(unknownUpdate.IsFailure);
        Assert.Equal("Cart.ItemNotFound", unknownUpdate.Error.Code);

        Assert.True(cart.RemoveItem(itemId, Now).IsSuccess);
        Assert.Empty(cart.Items);
    }
}
