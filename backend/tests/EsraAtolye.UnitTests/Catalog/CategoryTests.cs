using EsraAtolye.Domain.Catalog;

namespace EsraAtolye.UnitTests.Catalog;

public sealed class CategoryTests
{
    [Fact]
    public void Create_returns_active_category_by_default()
    {
        var result = Category.Create("  Elbiseler ", "elbiseler", 1);

        Assert.True(result.IsSuccess);
        Assert.Equal("Elbiseler", result.Value.Name);
        Assert.Equal("elbiseler", result.Value.Slug.Value);
        Assert.Equal(1, result.Value.SortOrder);
        Assert.True(result.Value.IsActive);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_name(string? name)
    {
        var result = Category.Create(name, "elbiseler", 1);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidName, result.Error);
    }

    [Theory]
    [InlineData("Elbiseler")]
    [InlineData("bluz ve gomlek")]
    [InlineData("")]
    public void Create_rejects_invalid_slug(string slug)
    {
        var result = Category.Create("Elbiseler", slug, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidSlug, result.Error);
    }
}
