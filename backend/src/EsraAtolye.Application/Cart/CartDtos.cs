using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Domain.Cart;

namespace EsraAtolye.Application.Cart;

public sealed record CartItemDto(
    Guid Id,
    CartItemKind Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    Guid? ProductId,
    string ProductName,
    string? Size,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record CartDto(
    Guid Id,
    IReadOnlyList<CartItemDto> Items,
    int ItemCount,
    decimal Subtotal,
    decimal ShippingFee,
    decimal Total,
    IReadOnlyList<ShippingOptionDto> ShippingOptions,
    DateTimeOffset UpdatedAt);

public sealed record CartMutationDto(CartDto Cart, string? NewGuestToken);

public sealed record CartLineSnapshot(
    Guid ItemId,
    CartItemKind Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    int Quantity);
