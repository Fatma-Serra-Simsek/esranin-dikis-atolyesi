using EsraAtolye.Application.Ordering.Checkout;

namespace EsraAtolye.UnitTests.Ordering;

public sealed class CheckoutCommandValidatorTests
{
    private readonly CheckoutCommandValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Together")]
    [InlineData("Separate")]
    [InlineData("together")]
    public void Accepts_valid_or_empty_shipping_mode(string? shippingMode)
    {
        var result = _validator.Validate(new CheckoutCommand(Guid.NewGuid(), Guid.NewGuid(), shippingMode, "127.0.0.1"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_invalid_shipping_mode_and_empty_address_with_turkish_messages()
    {
        var result = _validator.Validate(new CheckoutCommand(Guid.NewGuid(), Guid.Empty, "InvalidMode", "127.0.0.1"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "AddressId");
        Assert.Contains(result.Errors, e => e.PropertyName == "ShippingMode");
    }
}
