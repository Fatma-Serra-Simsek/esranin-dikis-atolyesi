using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Shipping;

internal sealed class ShippingFeeCalculator(IShippingSettings settings) : IShippingFeeCalculator
{
    public decimal CalculateForShipment(decimal shipmentSubtotal)
    {
        var roundedSubtotal = OrderTotals.Round(shipmentSubtotal);
        if (roundedSubtotal <= 0m)
        {
            return 0m;
        }

        var threshold = OrderTotals.Round(settings.FreeThreshold);
        if (settings.IsFreeShippingEnabled && roundedSubtotal >= threshold)
        {
            return 0m;
        }

        return OrderTotals.Round(settings.Fee);
    }

    public decimal CalculateForShipments(IEnumerable<decimal> shipmentSubtotals)
    {
        ArgumentNullException.ThrowIfNull(shipmentSubtotals);

        decimal totalFee = 0m;
        foreach (var subtotal in shipmentSubtotals)
        {
            totalFee += CalculateForShipment(subtotal);
        }

        return OrderTotals.Round(totalFee);
    }

    public OrderTotals CalculateTotals(IEnumerable<decimal> shipmentSubtotals)
    {
        ArgumentNullException.ThrowIfNull(shipmentSubtotals);

        var list = shipmentSubtotals.Select(OrderTotals.Round).ToList();
        var subtotal = OrderTotals.Round(list.Sum());
        var shippingFee = CalculateForShipments(list);
        var total = OrderTotals.Round(subtotal + shippingFee);
        return new OrderTotals(subtotal, shippingFee, total);
    }

    public OrderTotals CalculateForLines(IEnumerable<OrderLinePricing> lines, ShippingMode shippingMode)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var lineList = lines.ToList();
        if (lineList.Count == 0)
        {
            return new OrderTotals(0m, 0m, 0m);
        }

        var productSubtotal = OrderTotals.Round(
            lineList.Where(l => !l.IsCustomOrder).Sum(l => OrderTotals.Round(l.UnitPrice * l.Quantity)));
        var customOrderSubtotal = OrderTotals.Round(
            lineList.Where(l => l.IsCustomOrder).Sum(l => OrderTotals.Round(l.UnitPrice * l.Quantity)));

        var hasProducts = lineList.Any(l => !l.IsCustomOrder);
        var hasCustomOrders = lineList.Any(l => l.IsCustomOrder);

        if (shippingMode == ShippingMode.Separate && hasProducts && hasCustomOrders)
        {
            return CalculateTotals([productSubtotal, customOrderSubtotal]);
        }

        return CalculateTotals([OrderTotals.Round(productSubtotal + customOrderSubtotal)]);
    }

    public IReadOnlyList<ShippingOptionDto> CalculateCartOptions(IEnumerable<OrderLinePricing> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var lineList = lines.ToList();
        var together = CalculateForLines(lineList, ShippingMode.Together);
        var options = new List<ShippingOptionDto>
        {
            new(ShippingMode.Together, together.ShippingFee, together.Total)
        };

        var hasProducts = lineList.Any(l => !l.IsCustomOrder);
        var hasCustomOrders = lineList.Any(l => l.IsCustomOrder);

        if (hasProducts && hasCustomOrders)
        {
            var separate = CalculateForLines(lineList, ShippingMode.Separate);
            options.Add(new ShippingOptionDto(ShippingMode.Separate, separate.ShippingFee, separate.Total));
        }

        return options;
    }
}
