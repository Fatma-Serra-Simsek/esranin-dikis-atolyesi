using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Common;

public sealed class GuardTests
{
    [Fact]
    public void AgainstNullOrEmpty_string_returns_value_when_valid()
    {
        const string name = "Esra";

        var result = Guard.AgainstNullOrEmpty(name);

        Assert.Equal("Esra", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AgainstNullOrEmpty_string_throws_ArgumentException_when_null_empty_or_whitespace(string? productName)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() => Guard.AgainstNullOrEmpty(productName));

        Assert.Equal(nameof(productName), exception.ParamName);
    }

    [Fact]
    public void AgainstNullOrEmpty_guid_returns_value_when_non_empty()
    {
        var categoryId = Guid.NewGuid();

        var result = Guard.AgainstNullOrEmpty(categoryId);

        Assert.Equal(categoryId, result);
    }

    [Fact]
    public void AgainstNullOrEmpty_guid_throws_ArgumentException_when_empty()
    {
        var categoryId = Guid.Empty;

        var exception = Assert.Throws<ArgumentException>(() => Guard.AgainstNullOrEmpty(categoryId));

        Assert.Equal(nameof(categoryId), exception.ParamName);
    }

    [Fact]
    public void AgainstNegative_returns_value_when_zero_or_positive()
    {
        Assert.Equal(0, Guard.AgainstNegative(0));
        Assert.Equal(10, Guard.AgainstNegative(10));
        Assert.Equal(0m, Guard.AgainstNegative(0m));
        Assert.Equal(199.90m, Guard.AgainstNegative(199.90m));
    }

    [Fact]
    public void AgainstNegative_throws_ArgumentOutOfRangeException_when_negative()
    {
        var stock = -1;
        var price = -0.01m;

        var intException = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.AgainstNegative(stock));
        var decimalException = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.AgainstNegative(price));

        Assert.Equal(nameof(stock), intException.ParamName);
        Assert.Equal(nameof(price), decimalException.ParamName);
    }

    [Theory]
    [InlineData(1, 1, 10)]
    [InlineData(5, 1, 10)]
    [InlineData(10, 1, 10)]
    public void AgainstOutOfRange_returns_value_when_within_bounds(int quantity, int min, int max)
    {
        var result = Guard.AgainstOutOfRange(quantity, min, max);

        Assert.Equal(quantity, result);
    }

    [Theory]
    [InlineData(0, 1, 10)]
    [InlineData(11, 1, 10)]
    public void AgainstOutOfRange_throws_ArgumentOutOfRangeException_when_outside_bounds(int quantity, int min, int max)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.AgainstOutOfRange(quantity, min, max));

        Assert.Equal(nameof(quantity), exception.ParamName);
    }

    [Fact]
    public void AgainstOutOfRange_throws_ArgumentException_when_min_is_greater_than_max()
    {
        Assert.Throws<ArgumentException>(() => Guard.AgainstOutOfRange(5, 10, 1));
    }
}
