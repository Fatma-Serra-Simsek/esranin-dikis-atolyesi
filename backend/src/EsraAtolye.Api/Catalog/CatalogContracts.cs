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
