using EsraAtolye.Domain.Catalog;

namespace EsraAtolye.UnitTests.Catalog;

public sealed class SlugTests
{
    [Theory]
    [InlineData("elbiseler")]
    [InlineData("keten-yazlik-elbise")]
    [InlineData("urun-2")]
    [InlineData("123")]
    public void Create_accepts_lowercase_digits_and_hyphen(string value)
    {
        var result = Slug.Create(value);

        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Elbise")]
    [InlineData("keten elbise")]
    [InlineData("keten_elbise")]
    [InlineData("çiçekli-elbise")]
    [InlineData("elbise/1")]
    public void Create_rejects_invalid_values(string? value)
    {
        var result = Slug.Create(value);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidSlug, result.Error);
    }

    [Fact]
    public void Error_code_and_message_are_defined()
    {
        Assert.Equal("Catalog.InvalidSlug", CatalogErrors.InvalidSlug.Code);
        Assert.False(string.IsNullOrWhiteSpace(CatalogErrors.InvalidSlug.Message));
    }
}
