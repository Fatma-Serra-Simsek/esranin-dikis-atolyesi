using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class Fabric : AggregateRoot<Guid>
{
    private readonly List<FabricImage> _images = [];

    private Fabric()
    {
    }

    private Fabric(
        Guid id,
        string name,
        string type,
        string color,
        string composition,
        StretchLevel stretchLevel,
        ThicknessLevel thicknessLevel,
        string? careInstructions,
        decimal pricePerMeter,
        decimal stockMeters,
        bool isActive) : base(id)
    {
        Name = name;
        Type = type;
        Color = color;
        Composition = composition;
        StretchLevel = stretchLevel;
        ThicknessLevel = thicknessLevel;
        CareInstructions = careInstructions;
        PricePerMeter = pricePerMeter;
        StockMeters = stockMeters;
        IsActive = isActive;
    }

    public string Name { get; private set; } = string.Empty;

    public string Type { get; private set; } = string.Empty;

    public string Color { get; private set; } = string.Empty;

    public string Composition { get; private set; } = string.Empty;

    public StretchLevel StretchLevel { get; private set; }

    public ThicknessLevel ThicknessLevel { get; private set; }

    public string? CareInstructions { get; private set; }

    public decimal PricePerMeter { get; private set; }

    public decimal StockMeters { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<FabricImage> Images => _images;

    /// <summary>Stokta metre varsa true.</summary>
    public bool IsInStock => StockMeters > 0;

    public static Result<Fabric> Create(
        string? name,
        string? type,
        string? color,
        string? composition,
        StretchLevel stretchLevel,
        ThicknessLevel thicknessLevel,
        string? careInstructions,
        decimal pricePerMeter,
        decimal stockMeters,
        bool isActive = true,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Fabric>(CatalogErrors.InvalidName);
        }

        if (string.IsNullOrWhiteSpace(type))
        {
            return Result.Failure<Fabric>(CatalogErrors.MissingFabricDetail("Kumaş türü"));
        }

        if (string.IsNullOrWhiteSpace(color))
        {
            return Result.Failure<Fabric>(CatalogErrors.MissingFabricDetail("Kumaş rengi"));
        }

        if (string.IsNullOrWhiteSpace(composition))
        {
            return Result.Failure<Fabric>(CatalogErrors.MissingFabricDetail("Kumaş karışımı"));
        }

        if (pricePerMeter < 0)
        {
            return Result.Failure<Fabric>(CatalogErrors.InvalidPrice);
        }

        if (stockMeters < 0)
        {
            return Result.Failure<Fabric>(CatalogErrors.NegativeStock);
        }

        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        var normalizedCare = string.IsNullOrWhiteSpace(careInstructions) ? null : careInstructions.Trim();

        return Result.Success(new Fabric(
            entityId,
            name.Trim(),
            type.Trim(),
            color.Trim(),
            composition.Trim(),
            stretchLevel,
            thicknessLevel,
            normalizedCare,
            pricePerMeter,
            stockMeters,
            isActive));
    }

    public Result<FabricImage> AddImage(string? url, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Result.Failure<FabricImage>(CatalogErrors.InvalidImageUrl);
        }

        var image = new FabricImage(Guid.NewGuid(), Id, url.Trim(), sortOrder);
        _images.Add(image);
        return Result.Success(image);
    }
}
