using System.Text.RegularExpressions;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record ProductVariantInput(string Size, int StockQuantity);

internal static partial class WorkshopProductValidationRules
{
    public const int MaxNameLength = 120;
    public const int MaxSlugLength = 130;
    public const int MaxDescriptionLength = 2000;
    public const decimal MaxPrice = 1_000_000m;
    public const int MaxSizeLength = 10;
    public const int MaxStockQuantity = 99_999;
    public const int MaxImages = 8;
    public const string ProductsUploadPrefix = "/uploads/products/";

    [GeneratedRegex("^[a-z0-9-]+$", RegexOptions.CultureInvariant)]
    public static partial Regex SlugRegex();

    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    public static bool HasUniqueSizes(IReadOnlyList<ProductVariantInput>? variants)
    {
        if (variants is null)
        {
            return true;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var variant in variants)
        {
            if (string.IsNullOrWhiteSpace(variant.Size))
            {
                continue;
            }

            if (!seen.Add(variant.Size.Trim().ToUpperInvariant()))
            {
                return false;
            }
        }

        return true;
    }

    public static async Task<bool> AllProductImagesExistAsync(
        IReadOnlyList<string>? urls,
        IFileStorage fileStorage,
        CancellationToken cancellationToken)
    {
        if (urls is null || urls.Count == 0)
        {
            return true;
        }

        foreach (var url in urls)
        {
            if (string.IsNullOrWhiteSpace(url)
                || !url.StartsWith(ProductsUploadPrefix, StringComparison.Ordinal)
                || !await fileStorage.ExistsAsync(url, cancellationToken))
            {
                return false;
            }
        }

        return true;
    }

    public static WorkshopProductDto ToWorkshopDto(Product product)
    {
        var variants = ProductVariantOrdering.Sort(
            product.Variants.Select(v => new ProductVariantDto(v.Id, v.Size, v.StockQuantity)));

        var images = product.Images
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new ProductImageDto(i.Id, i.Url, i.SortOrder))
            .ToList();

        return new WorkshopProductDto(
            product.Id,
            product.CategoryId,
            product.Name,
            product.Slug.Value,
            product.Description,
            product.Price,
            product.GarmentTemplateId,
            variants,
            images,
            product.CreatedAt,
            product.IsActive);
    }

    public static void AddVariantItemRules(AbstractValidator<ProductVariantInput> validator)
    {
        validator.RuleFor(v => v.Size)
            .NotEmpty().WithMessage("Beden boş olamaz.")
            .MaximumLength(MaxSizeLength).WithMessage($"Beden en fazla {MaxSizeLength} karakter olabilir.");

        validator.RuleFor(v => v.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stok adedi negatif olamaz.")
            .LessThanOrEqualTo(MaxStockQuantity).WithMessage($"Stok adedi en fazla {MaxStockQuantity} olabilir.");
    }
}

internal sealed class ProductVariantInputValidator : AbstractValidator<ProductVariantInput>
{
    public ProductVariantInputValidator() => WorkshopProductValidationRules.AddVariantItemRules(this);
}
