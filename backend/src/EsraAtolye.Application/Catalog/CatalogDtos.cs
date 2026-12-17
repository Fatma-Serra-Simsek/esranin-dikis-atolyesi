namespace EsraAtolye.Application.Catalog;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    int SortOrder,
    bool IsActive);

public sealed record ProductSummaryDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    decimal Price,
    string? ImageUrl,
    bool InStock);

public sealed record ProductVariantDto(
    Guid Id,
    string Size,
    int StockQuantity);

public sealed record ProductImageDto(
    Guid Id,
    string Url,
    int SortOrder);

public sealed record ProductDetailDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantDto> Variants,
    IReadOnlyList<ProductImageDto> Images,
    DateTimeOffset CreatedAt);

public sealed record WorkshopProductDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantDto> Variants,
    IReadOnlyList<ProductImageDto> Images,
    DateTimeOffset CreatedAt,
    bool IsActive);

public sealed record FabricSummaryDto(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    string? ImageUrl,
    bool InStock);

public sealed record FabricImageDto(
    Guid Id,
    string Url,
    int SortOrder);

public sealed record FabricDetailDto(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    string? CareInstructions,
    decimal StockMeters,
    IReadOnlyList<FabricImageDto> Images);

public sealed record WorkshopFabricDto(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    string? CareInstructions,
    decimal StockMeters,
    IReadOnlyList<FabricImageDto> Images,
    bool IsActive);
