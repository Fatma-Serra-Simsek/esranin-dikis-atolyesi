using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

public sealed class ShippingFeeCalculatorTests
{
    private readonly ShippingFeeCalculator _calculator = new(new StubShippingSettings(90.00m, 1500.00m));

    [Fact]
    public void Empty_cart_has_zero_shipping_and_single_together_option()
    {
        var totals = _calculator.CalculateForLines([], ShippingMode.Together);
        var options = _calculator.CalculateCartOptions([]);

        Assert.Equal(0m, totals.Subtotal);
        Assert.Equal(0m, totals.ShippingFee);
        Assert.Equal(0m, totals.Total);

        var option = Assert.Single(options);
        Assert.Equal(ShippingMode.Together, option.Mode);
        Assert.Equal(0m, option.ShippingFee);
        Assert.Equal(0m, option.Total);
    }

    [Fact]
    public void Below_threshold_charges_shipping_fee()
    {
        var totals = _calculator.CalculateForLines([new OrderLinePricing(1499.99m, 1, false)], ShippingMode.Together);

        Assert.Equal(1499.99m, totals.Subtotal);
        Assert.Equal(90.00m, totals.ShippingFee);
        Assert.Equal(1589.99m, totals.Total);
    }

    [Fact]
    public void At_exact_threshold_shipping_is_free()
    {
        var totals = _calculator.CalculateForLines([new OrderLinePricing(1500.00m, 1, false)], ShippingMode.Together);

        Assert.Equal(1500.00m, totals.Subtotal);
        Assert.Equal(0m, totals.ShippingFee);
        Assert.Equal(1500.00m, totals.Total);
    }

    [Fact]
    public void Above_threshold_shipping_is_free()
    {
        var totals = _calculator.CalculateForLines([new OrderLinePricing(1500.01m, 1, false)], ShippingMode.Together);

        Assert.Equal(1500.01m, totals.Subtotal);
        Assert.Equal(0m, totals.ShippingFee);
        Assert.Equal(1500.01m, totals.Total);
    }

    [Fact]
    public void Rounding_uses_away_from_zero_to_two_decimals()
    {
        var totals = _calculator.CalculateForLines(
            [
                new OrderLinePricing(10.005m, 1, false),
                new OrderLinePricing(10.015m, 1, false)
            ],
            ShippingMode.Together);

        Assert.Equal(20.03m, totals.Subtotal);
        Assert.Equal(90.00m, totals.ShippingFee);
        Assert.Equal(110.03m, totals.Total);
    }

    [Fact]
    public void Single_item_kind_returns_only_together_option()
    {
        var options = _calculator.CalculateCartOptions([new OrderLinePricing(500.00m, 2, false)]);

        var option = Assert.Single(options);
        Assert.Equal(ShippingMode.Together, option.Mode);
        Assert.Equal(90.00m, option.ShippingFee);
        Assert.Equal(1090.00m, option.Total);
    }

    [Fact]
    public void Mixed_cart_returns_together_and_separate_options_per_shipment()
    {
        OrderLinePricing[] lines =
        [
            new(1000.00m, 1, false),
            new(800.00m, 1, true)
        ];

        var options = _calculator.CalculateCartOptions(lines);

        Assert.Equal(2, options.Count);
        Assert.Equal(new ShippingOptionDto(ShippingMode.Together, 0m, 1800.00m), options[0]);
        Assert.Equal(new ShippingOptionDto(ShippingMode.Separate, 180.00m, 1980.00m), options[1]);
    }

    [Fact]
    public void Separate_shipping_applies_threshold_independently_per_shipment()
    {
        OrderLinePricing[] lines =
        [
            new(1600.00m, 1, false),
            new(800.00m, 1, true)
        ];

        var together = _calculator.CalculateForLines(lines, ShippingMode.Together);
        var separate = _calculator.CalculateForLines(lines, ShippingMode.Separate);

        Assert.Equal(0m, together.ShippingFee);
        Assert.Equal(2400.00m, together.Total);

        Assert.Equal(90.00m, separate.ShippingFee);
        Assert.Equal(2490.00m, separate.Total);
    }

    private sealed class StubShippingSettings(decimal fee, decimal freeThreshold) : IShippingSettings
    {
        public decimal Fee => fee;
        public decimal FreeThreshold => freeThreshold;
    }
}
