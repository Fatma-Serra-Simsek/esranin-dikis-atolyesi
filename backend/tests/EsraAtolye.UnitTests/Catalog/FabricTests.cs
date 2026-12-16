using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Catalog;

public sealed class FabricTests
{
    private static Result<Fabric> Create(
        string? name = "Bej Keten",
        string? type = "Keten",
        string? color = "Bej",
        string? composition = "%100 keten",
        decimal pricePerMeter = 320m,
        decimal stockMeters = 42.5m) =>
        Fabric.Create(name, type, color, composition, StretchLevel.Low, ThicknessLevel.Medium, null, pricePerMeter, stockMeters);

    [Fact]
    public void Create_sets_fields_and_defaults_to_active()
    {
        var result = Fabric.Create(
            " Bej Keten ", "Keten", "Bej", "%100 keten", StretchLevel.High, ThicknessLevel.Thick, " 30°C yıkayın ", 320m, 42.5m);

        Assert.True(result.IsSuccess);
        var fabric = result.Value;
        Assert.Equal("Bej Keten", fabric.Name);
        Assert.Equal(StretchLevel.High, fabric.StretchLevel);
        Assert.Equal(ThicknessLevel.Thick, fabric.ThicknessLevel);
        Assert.Equal("30°C yıkayın", fabric.CareInstructions);
        Assert.Equal(320m, fabric.PricePerMeter);
        Assert.Equal(42.5m, fabric.StockMeters);
        Assert.True(fabric.IsActive);
    }

    [Fact]
    public void Create_allows_empty_care_instructions()
    {
        var result = Fabric.Create("A", "Keten", "Bej", "x", StretchLevel.None, ThicknessLevel.Thin, "  ", 1m, 0m);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.CareInstructions);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_rejects_empty_name(string? name)
    {
        var result = Create(name: name);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_rejects_negative_price_per_meter()
    {
        var result = Create(pricePerMeter: -1m);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidPrice, result.Error);
    }

    [Fact]
    public void Create_rejects_negative_stock_meters()
    {
        var result = Create(stockMeters: -0.5m);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.NegativeStock, result.Error);
    }

    [Theory]
    [InlineData("type", "Kumaş türü boş olamaz.")]
    [InlineData("color", "Kumaş rengi boş olamaz.")]
    [InlineData("composition", "Kumaş karışımı boş olamaz.")]
    public void Create_rejects_missing_detail_with_field_specific_message(string field, string expectedMessage)
    {
        var result = field switch
        {
            "type" => Create(type: " "),
            "color" => Create(color: ""),
            _ => Create(composition: null)
        };

        Assert.True(result.IsFailure);
        Assert.Equal("Catalog.MissingFabricDetail", result.Error.Code);
        Assert.Equal(expectedMessage, result.Error.Message);
    }

    [Fact]
    public void AddImage_adds_image()
    {
        var fabric = Create().Value;

        var result = fabric.AddImage("/uploads/fabrics/a.webp", 0);

        Assert.True(result.IsSuccess);
        Assert.Single(fabric.Images);
        Assert.Equal(fabric.Id, result.Value.FabricId);
    }

    [Fact]
    public void AddImage_rejects_empty_url()
    {
        var fabric = Create().Value;

        var result = fabric.AddImage(" ", 0);

        Assert.True(result.IsFailure);
        Assert.Equal(CatalogErrors.InvalidImageUrl, result.Error);
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.01, true)]
    [InlineData(42.5, true)]
    public void IsInStock_is_true_only_when_stock_meters_positive(double meters, bool expected)
    {
        var fabric = Create(stockMeters: (decimal)meters).Value;

        Assert.Equal(expected, fabric.IsInStock);
    }
}
