using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Shipping;

public interface IShippingFeeCalculator
{
    decimal CalculateForShipment(decimal shipmentSubtotal);

    decimal CalculateForShipments(IEnumerable<decimal> shipmentSubtotals);

    OrderTotals CalculateTotals(IEnumerable<decimal> shipmentSubtotals);

    OrderTotals CalculateForLines(IEnumerable<OrderLinePricing> lines, ShippingMode shippingMode);

    IReadOnlyList<ShippingOptionDto> CalculateCartOptions(IEnumerable<OrderLinePricing> lines);
}
