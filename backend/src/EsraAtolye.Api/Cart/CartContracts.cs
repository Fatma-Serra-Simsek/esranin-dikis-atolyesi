using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Ordering.Shipping;

namespace EsraAtolye.Api.Cart;

public sealed record AddCartItemRequest(Guid ProductVariantId, int Quantity);

public sealed record UpdateCartItemRequest(int Quantity);

public sealed record ShippingOptionResponse(string Mode, decimal ShippingFee, decimal Total)
{
    public static ShippingOptionResponse FromDto(ShippingOptionDto dto) =>
        new(dto.Mode.ToString(), dto.ShippingFee, dto.Total);
}

public sealed record CartItemResponse(
    Guid Id,
    string Kind,
    Guid? ProductVariantId,
    Guid? CustomOrderId,
    Guid? ProductId,
    string ProductName,
    string? Size,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal)
{
    public static CartItemResponse FromDto(CartItemDto dto) =>
        new(
            dto.Id,
            dto.Kind.ToString(),
            dto.ProductVariantId,
            dto.CustomOrderId,
            dto.ProductId,
            dto.ProductName,
            dto.Size,
            dto.ImageUrl,
            dto.UnitPrice,
            dto.Quantity,
            dto.LineTotal);
}

public sealed record CartResponse(
    Guid Id,
    IReadOnlyList<CartItemResponse> Items,
    int ItemCount,
    decimal Subtotal,
    decimal ShippingFee,
    decimal Total,
    IReadOnlyList<ShippingOptionResponse> ShippingOptions,
    DateTimeOffset UpdatedAt)
{
    public static CartResponse FromDto(CartDto dto) =>
        new(
            dto.Id,
            dto.Items.Select(CartItemResponse.FromDto).ToArray(),
            dto.ItemCount,
            dto.Subtotal,
            dto.ShippingFee,
            dto.Total,
            dto.ShippingOptions.Select(ShippingOptionResponse.FromDto).ToArray(),
            dto.UpdatedAt);
}

public sealed record AddCustomOrderToCartRequest(Guid CustomOrderId);
