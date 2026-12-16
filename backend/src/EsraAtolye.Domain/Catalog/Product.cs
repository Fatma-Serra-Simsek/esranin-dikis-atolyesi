using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class Product : AggregateRoot<Guid>
{
    private readonly List<ProductVariant> _variants = [];
    private readonly List<ProductImage> _images = [];

    private Product()
    {
    }

    private Product(
        Guid id,
        Guid categoryId,
        string name,
        Slug slug,
        string? description,
        decimal price,
        Guid? garmentTemplateId,
        bool isActive,
        DateTimeOffset createdAt) : base(id)
    {
        CategoryId = categoryId;
        Name = name;
        Slug = slug;
        Description = description;
        Price = price;
        GarmentTemplateId = garmentTemplateId;
        IsActive = isActive;
        CreatedAt = createdAt;
    }

    public Guid CategoryId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Slug Slug { get; private set; } = null!;

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    /// <summary>Tailoring şablonuna id bağı; veritabanında FK yoktur.</summary>
    public Guid? GarmentTemplateId { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<ProductVariant> Variants => _variants;

    public IReadOnlyCollection<ProductImage> Images => _images;

    /// <summary>En az bir bedende stok varsa true.</summary>
    public bool IsInStock => _variants.Any(v => v.StockQuantity > 0);

    public static Result<Product> Create(
        Guid categoryId,
        string? name,
        string? slug,
        string? description,
        decimal price,
        Guid? garmentTemplateId,
        DateTimeOffset createdAt,
        bool isActive = true,
        Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(categoryId);

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Product>(CatalogErrors.InvalidName);
        }

        var slugResult = Slug.Create(slug);
        if (slugResult.IsFailure)
        {
            return Result.Failure<Product>(slugResult.Error);
        }

        if (price < 0)
        {
            return Result.Failure<Product>(CatalogErrors.InvalidPrice);
        }

        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        return Result.Success(new Product(
            entityId,
            categoryId,
            name.Trim(),
            slugResult.Value,
            normalizedDescription,
            price,
            garmentTemplateId,
            isActive,
            createdAt));
    }

    public Result<ProductVariant> AddVariant(string? size, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(size))
        {
            return Result.Failure<ProductVariant>(CatalogErrors.InvalidSize);
        }

        if (stockQuantity < 0)
        {
            return Result.Failure<ProductVariant>(CatalogErrors.NegativeStock);
        }

        // Türkçe kültür kullanılmaz: "i" harfi yanlış dönüşmesin.
        var normalizedSize = size.Trim().ToUpperInvariant();

        if (_variants.Any(v => string.Equals(v.Size, normalizedSize, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure<ProductVariant>(CatalogErrors.DuplicateSize);
        }

        var variant = new ProductVariant(Guid.NewGuid(), Id, normalizedSize, stockQuantity);
        _variants.Add(variant);
        return Result.Success(variant);
    }

    public Result<ProductImage> AddImage(string? url, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Result.Failure<ProductImage>(CatalogErrors.InvalidImageUrl);
        }

        var image = new ProductImage(Guid.NewGuid(), Id, url.Trim(), sortOrder);
        _images.Add(image);
        return Result.Success(image);
    }
}
