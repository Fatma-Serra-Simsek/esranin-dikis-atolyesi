using EsraAtolye.Domain.Catalog;

namespace EsraAtolye.UnitTests.Catalog;

public sealed class ProductTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static Product NewProduct() =>
        Product.Create(Guid.NewGuid(), "Keten Elbise", "keten-elbise", "Açıklama", 1249.90m, null, Now).Value;

    [Fact]
    public void Create_sets_fields_and_defaults_to_active()
    {
        var categoryId = Guid.NewGuid();

        var result = Product.Create(categoryId, " Keten Elbise ", "keten-elbise", "  ", 1249.90m, null, Now);

        Assert.True(result.IsSuccess);
        var product = result.Value;
        Assert.Equal(categoryId, product.CategoryId);
        Assert.Equal("Keten Elbise", product.Name);
        Assert.Equal("keten-elbise", product.Slug.Value);
        Assert.Null(product.Description);
        Assert.Equal(1249.90m, product.Price);
        Assert.Null(product.GarmentTemplateId);
        Assert.True(product.IsActive);
        Assert.Equal(Now, product.CreatedAt);
    }

    [Fact]
    public void Create_allows_zero_price()
    {
        var result = Product.Create(Guid.NewGuid(), "Hediye", "hediye", null, 0m, null, Now);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_rejects_negative_price()
    {
        var result = Product.Create(Guid.NewGuid(), "Elbise", "elbise", null, -0.01m, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidPrice, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_rejects_empty_name(string? name)
    {
        var result = Product.Create(Guid.NewGuid(), name, "elbise", null, 10m, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidName, result.Error);
    }

    [Theory]
    [InlineData("Elbise")]
    [InlineData("keten elbise")]
    [InlineData("")]
    [InlineData(null)]
    public void Create_rejects_invalid_slug(string? slug)
    {
        var result = Product.Create(Guid.NewGuid(), "Elbise", slug, null, 10m, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidSlug, result.Error);
    }

    [Fact]
    public void AddVariant_normalizes_size_to_upper_case_and_trims()
    {
        var product = NewProduct();

        var result = product.AddVariant(" m ", 4);

        Assert.True(result.IsSuccess);
        Assert.Equal("M", result.Value.Size);
        Assert.Equal(4, result.Value.StockQuantity);
        Assert.Equal(product.Id, result.Value.ProductId);
        Assert.Single(product.Variants);
    }

    [Fact]
    public void AddVariant_rejects_negative_stock()
    {
        var product = NewProduct();

        var result = product.AddVariant("M", -1);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.NegativeStock, result.Error);
        Assert.Empty(product.Variants);
    }

    [Theory]
    [InlineData("M", "M")]
    [InlineData("M", "m")]
    [InlineData("M", " m ")]
    [InlineData("xl", "XL")]
    public void AddVariant_rejects_duplicate_size(string first, string second)
    {
        var product = NewProduct();
        Assert.True(product.AddVariant(first, 1).IsSuccess);

        var result = product.AddVariant(second, 2);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.DuplicateSize, result.Error);
        Assert.Single(product.Variants);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddVariant_rejects_empty_size(string? size)
    {
        var result = NewProduct().AddVariant(size, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidSize, result.Error);
    }

    [Fact]
    public void AddImage_adds_image_with_sort_order()
    {
        var product = NewProduct();

        var result = product.AddImage("/uploads/products/a.webp", 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("/uploads/products/a.webp", result.Value.Url);
        Assert.Equal(2, result.Value.SortOrder);
        Assert.Single(product.Images);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddImage_rejects_empty_url(string? url)
    {
        var product = NewProduct();

        var result = product.AddImage(url, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidImageUrl, result.Error);
        Assert.Empty(product.Images);
    }

    [Fact]
    public void IsInStock_is_false_without_variants()
    {
        Assert.False(NewProduct().IsInStock);
    }

    [Fact]
    public void IsInStock_is_false_when_all_variants_have_zero_stock()
    {
        var product = NewProduct();
        product.AddVariant("S", 0);
        product.AddVariant("M", 0);

        Assert.False(product.IsInStock);
    }

    [Fact]
    public void IsInStock_is_true_when_any_variant_has_stock()
    {
        var product = NewProduct();
        product.AddVariant("S", 0);
        product.AddVariant("M", 3);

        Assert.True(product.IsInStock);
    }

    [Fact]
    public void DecreaseStock_reduces_quantity_and_rejects_insufficient_or_non_positive()
    {
        var product = NewProduct();
        var variant = product.AddVariant("M", 3).Value;

        Assert.True(variant.DecreaseStock(2).IsSuccess);
        Assert.Equal(1, variant.StockQuantity);

        var insufficient = variant.DecreaseStock(2);
        Assert.True(insufficient.IsFailure);
        Assert.Equal(CatalogErrors.InsufficientStock, insufficient.Error);
        Assert.Equal(1, variant.StockQuantity);

        Assert.Throws<ArgumentOutOfRangeException>(() => variant.DecreaseStock(0));
        Assert.Equal(1, variant.StockQuantity);
    }
}
