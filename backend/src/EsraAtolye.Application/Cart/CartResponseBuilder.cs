using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Domain.Cart;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

internal sealed class CartResponseBuilder(
    IProductVariantLookup variantLookup,
    IShippingFeeCalculator shippingFeeCalculator,
    TimeProvider timeProvider)
{
    public CartDto BuildEmpty()
    {
        var options = shippingFeeCalculator.CalculateCartOptions([]);
        var together = options[0];

        return new CartDto(
            Guid.Empty,
            [],
            0,
            0m,
            together.ShippingFee,
            together.Total,
            options,
            timeProvider.GetUtcNow());
    }

    public async Task<(CartDto Dto, bool PrunedUnavailable)> BuildAndPruneAsync(
        CartEntity cart,
        CancellationToken cancellationToken)
    {
        var variantIds = cart.Items
            .Where(i => i.Kind == CartItemKind.Product && i.ProductVariantId.HasValue)
            .Select(i => i.ProductVariantId!.Value)
            .Distinct()
            .ToArray();

        var variants = variantIds.Length > 0
            ? await variantLookup.GetByIdsAsync(variantIds, cancellationToken)
            : new Dictionary<Guid, ProductVariantSnapshot>();

        var unavailableIds = new HashSet<Guid>();
        foreach (var variantId in variantIds)
        {
            if (!variants.TryGetValue(variantId, out var snapshot) || !snapshot.IsAvailable)
            {
                unavailableIds.Add(variantId);
            }
        }

        var pruned = cart.RemoveUnavailableProductItems(unavailableIds, timeProvider.GetUtcNow());

        var itemDtos = new List<CartItemDto>();
        var pricingLines = new List<OrderLinePricing>();

        foreach (var item in cart.Items)
        {
            if (item.Kind != CartItemKind.Product || !item.ProductVariantId.HasValue)
            {
                // CustomOrder satırlarının okunması g7-02'dedir.
                continue;
            }

            if (!variants.TryGetValue(item.ProductVariantId.Value, out var snapshot))
            {
                continue;
            }

            var unitPrice = OrderTotals.Round(snapshot.UnitPrice);
            var lineTotal = OrderTotals.Round(unitPrice * item.Quantity);

            itemDtos.Add(new CartItemDto(
                item.Id,
                item.Kind,
                item.ProductVariantId,
                null,
                snapshot.ProductId,
                snapshot.ProductName,
                snapshot.Size,
                snapshot.ImageUrl,
                unitPrice,
                item.Quantity,
                lineTotal));

            pricingLines.Add(new OrderLinePricing(unitPrice, item.Quantity, false));
        }

        var itemCount = itemDtos.Sum(i => i.Quantity);
        var subtotal = OrderTotals.Round(itemDtos.Sum(i => i.LineTotal));
        var options = shippingFeeCalculator.CalculateCartOptions(pricingLines);
        var together = options[0];

        var dto = new CartDto(
            cart.Id,
            itemDtos,
            itemCount,
            subtotal,
            together.ShippingFee,
            together.Total,
            options,
            cart.UpdatedAt);

        return (dto, pruned);
    }
}
