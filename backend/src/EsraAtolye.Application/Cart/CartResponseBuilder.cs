using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Cart;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

internal sealed class CartResponseBuilder(
    IProductVariantLookup variantLookup,
    ICustomOrderCartInfo customOrderCartInfo,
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

        // Özel dikim satırları (g7-02): adı ve fiyatı Tailoring'den okunur. Sahibinin Approved siparişi olmayan satır
        // artık satın alınamaz; G5'teki satıştan kalkan ürün gibi sepetten düşer.
        var customOrderIds = cart.Items
            .Where(i => i.Kind == CartItemKind.CustomOrder && i.CustomOrderId.HasValue)
            .Select(i => i.CustomOrderId!.Value)
            .Distinct()
            .ToArray();
        var customOrders = await customOrderCartInfo.GetAsync(customOrderIds, cancellationToken);
        var unavailableCustomOrders = customOrderIds
            .Where(id => !customOrders.TryGetValue(id, out var info)
                         || !cart.UserId.HasValue
                         || !info.IsPurchasableBy(cart.UserId.Value))
            .ToHashSet();
        pruned |= cart.RemoveUnavailableCustomOrderItems(unavailableCustomOrders, timeProvider.GetUtcNow());

        var itemDtos = new List<CartItemDto>();
        var pricingLines = new List<OrderLinePricing>();

        foreach (var item in cart.Items)
        {
            if (item.Kind == CartItemKind.CustomOrder)
            {
                if (item.CustomOrderId is not { } customOrderId || !customOrders.TryGetValue(customOrderId, out var info))
                {
                    continue;
                }

                var customPrice = OrderTotals.Round(info.LatestQuotePrice!.Value);
                itemDtos.Add(new CartItemDto(
                    item.Id,
                    item.Kind,
                    null,
                    customOrderId,
                    null,
                    info.DisplayName,
                    null,
                    null,
                    customPrice,
                    1,
                    customPrice));
                pricingLines.Add(new OrderLinePricing(customPrice, 1, true));
                continue;
            }

            if (!item.ProductVariantId.HasValue)
            {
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
