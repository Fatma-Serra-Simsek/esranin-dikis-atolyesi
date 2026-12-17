using System.Text.Json.Serialization;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Paging;

namespace EsraAtolye.Api.Catalog;

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    int SortOrder,
    bool IsActive)
{
    public static CategoryResponse FromDto(CategoryDto dto) =>
        new(dto.Id, dto.Name, dto.Slug, dto.SortOrder, dto.IsActive);
}

public sealed record ProductSummaryResponse(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    decimal Price,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImageUrl,
    bool InStock)
{
    public static ProductSummaryResponse FromDto(ProductSummaryDto dto) =>
        new(dto.Id, dto.CategoryId, dto.Name, dto.Slug, dto.Price, dto.ImageUrl, dto.InStock);
}

public sealed record ProductPageResponse(
    IReadOnlyList<ProductSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static ProductPageResponse FromDto(PagedResult<ProductSummaryDto> dto) =>
        new(dto.Items.Select(ProductSummaryResponse.FromDto).ToList(), dto.Page, dto.PageSize, dto.TotalCount);
}

public sealed record ProductVariantResponse(
    Guid Id,
    string Size,
    int StockQuantity)
{
    public static ProductVariantResponse FromDto(ProductVariantDto dto) =>
        new(dto.Id, dto.Size, dto.StockQuantity);
}

public sealed record ProductImageResponse(
    Guid Id,
    string Url,
    int SortOrder)
{
    public static ProductImageResponse FromDto(ProductImageDto dto) =>
        new(dto.Id, dto.Url, dto.SortOrder);
}

public sealed record ProductDetailResponse(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantResponse> Variants,
    IReadOnlyList<ProductImageResponse> Images,
    DateTimeOffset CreatedAt)
{
    public static ProductDetailResponse FromDto(ProductDetailDto dto) =>
        new(
            dto.Id,
            dto.CategoryId,
            dto.Name,
            dto.Slug,
            dto.Description,
            dto.Price,
            dto.GarmentTemplateId,
            dto.Variants.Select(ProductVariantResponse.FromDto).ToList(),
            dto.Images.Select(ProductImageResponse.FromDto).ToList(),
            dto.CreatedAt);
}

public sealed record FabricSummaryResponse(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImageUrl,
    bool InStock)
{
    public static FabricSummaryResponse FromDto(FabricSummaryDto dto) =>
        new(
            dto.Id,
            dto.Name,
            dto.Type,
            dto.Color,
            dto.Composition,
            dto.StretchLevel,
            dto.ThicknessLevel,
            dto.PricePerMeter,
            dto.ImageUrl,
            dto.InStock);
}

public sealed record FabricPageResponse(
    IReadOnlyList<FabricSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static FabricPageResponse FromDto(PagedResult<FabricSummaryDto> dto) =>
        new(dto.Items.Select(FabricSummaryResponse.FromDto).ToList(), dto.Page, dto.PageSize, dto.TotalCount);
}

public sealed record FabricImageResponse(
    Guid Id,
    string Url,
    int SortOrder)
{
    public static FabricImageResponse FromDto(FabricImageDto dto) =>
        new(dto.Id, dto.Url, dto.SortOrder);
}

public sealed record FabricDetailResponse(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CareInstructions,
    decimal StockMeters,
    IReadOnlyList<FabricImageResponse> Images)
{
    public static FabricDetailResponse FromDto(FabricDetailDto dto) =>
        new(
            dto.Id,
            dto.Name,
            dto.Type,
            dto.Color,
            dto.Composition,
            dto.StretchLevel,
            dto.ThicknessLevel,
            dto.PricePerMeter,
            dto.CareInstructions,
            dto.StockMeters,
            dto.Images.Select(FabricImageResponse.FromDto).ToList());
}

public sealed record UploadResponse(string Url);

public sealed record ActiveStatusRequest(bool IsActive);

public sealed record ProductVariantRequest(string Size, int StockQuantity);

public sealed record ProductUpsertRequest(
    Guid CategoryId,
    string Name,
    string? Slug,
    string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantRequest> Variants,
    IReadOnlyList<string> ImageUrls);

public sealed record WorkshopProductResponse(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Slug,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantResponse> Variants,
    IReadOnlyList<ProductImageResponse> Images,
    DateTimeOffset CreatedAt,
    bool IsActive)
{
    public static WorkshopProductResponse FromDto(WorkshopProductDto dto) =>
        new(
            dto.Id,
            dto.CategoryId,
            dto.Name,
            dto.Slug,
            dto.Description,
            dto.Price,
            dto.GarmentTemplateId,
            dto.Variants.Select(ProductVariantResponse.FromDto).ToList(),
            dto.Images.Select(ProductImageResponse.FromDto).ToList(),
            dto.CreatedAt,
            dto.IsActive);
}

public sealed record WorkshopProductPageResponse(
    IReadOnlyList<WorkshopProductResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static WorkshopProductPageResponse FromDto(PagedResult<WorkshopProductDto> dto) =>
        new(dto.Items.Select(WorkshopProductResponse.FromDto).ToList(), dto.Page, dto.PageSize, dto.TotalCount);
}

public sealed record FabricUpsertRequest(
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    string? CareInstructions,
    decimal PricePerMeter,
    decimal StockMeters,
    IReadOnlyList<string> ImageUrls);

public sealed record WorkshopFabricResponse(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    decimal PricePerMeter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CareInstructions,
    decimal StockMeters,
    IReadOnlyList<FabricImageResponse> Images,
    bool IsActive)
{
    public static WorkshopFabricResponse FromDto(WorkshopFabricDto dto) =>
        new(
            dto.Id,
            dto.Name,
            dto.Type,
            dto.Color,
            dto.Composition,
            dto.StretchLevel,
            dto.ThicknessLevel,
            dto.PricePerMeter,
            dto.CareInstructions,
            dto.StockMeters,
            dto.Images.Select(FabricImageResponse.FromDto).ToList(),
            dto.IsActive);
}

public sealed record WorkshopFabricPageResponse(
    IReadOnlyList<WorkshopFabricResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static WorkshopFabricPageResponse FromDto(PagedResult<WorkshopFabricDto> dto) =>
        new(dto.Items.Select(WorkshopFabricResponse.FromDto).ToList(), dto.Page, dto.PageSize, dto.TotalCount);
}
