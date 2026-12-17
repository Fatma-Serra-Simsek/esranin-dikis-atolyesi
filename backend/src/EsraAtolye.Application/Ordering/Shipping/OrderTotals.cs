using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Shipping;

public sealed record OrderLinePricing(decimal UnitPrice, int Quantity, bool IsCustomOrder);

public sealed record OrderTotals(decimal Subtotal, decimal ShippingFee, decimal Total)
{
    public static decimal Round(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}

public sealed record ShippingOptionDto(ShippingMode Mode, decimal ShippingFee, decimal Total);
