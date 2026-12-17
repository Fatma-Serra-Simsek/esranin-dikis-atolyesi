using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record CreateWorkshopProductCommand(
    Guid CategoryId,
    string Name,
    string? Slug,
    string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantInput> Variants,
    IReadOnlyList<string> ImageUrls) : ICommand<Result<WorkshopProductDto>>;

public sealed class CreateWorkshopProductCommandValidator : AbstractValidator<CreateWorkshopProductCommand>
{
    public CreateWorkshopProductCommandValidator(IProductQueries productQueries, IFileStorage fileStorage)
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Kategori seçilmelidir.")
            .MustAsync(async (categoryId, ct) => await productQueries.CategoryExistsAsync(categoryId, ct))
            .When(x => x.CategoryId != Guid.Empty, ApplyConditionTo.CurrentValidator)
            .WithMessage("Kategori bulunamadı.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ürün adı zorunludur.")
            .MaximumLength(WorkshopProductValidationRules.MaxNameLength)
            .WithMessage($"Ürün adı en fazla {WorkshopProductValidationRules.MaxNameLength} karakter olabilir.");

        RuleFor(x => x.Slug)
            .MaximumLength(WorkshopProductValidationRules.MaxSlugLength)
            .WithMessage($"Kısa ad en fazla {WorkshopProductValidationRules.MaxSlugLength} karakter olabilir.")
            .Matches(WorkshopProductValidationRules.SlugRegex())
            .WithMessage("Kısa ad yalnızca küçük harf, rakam ve tire içerebilir.")
            .When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Description)
            .MaximumLength(WorkshopProductValidationRules.MaxDescriptionLength)
            .WithMessage($"Açıklama en fazla {WorkshopProductValidationRules.MaxDescriptionLength} karakter olabilir.")
            .When(x => x.Description is not null);

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Fiyat 0'dan büyük olmalıdır.")
            .LessThanOrEqualTo(WorkshopProductValidationRules.MaxPrice)
            .WithMessage("Fiyat en fazla 1.000.000 TL olabilir.")
            .Must(WorkshopProductValidationRules.HasAtMostTwoDecimals)
            .WithMessage("Fiyat en fazla iki ondalık basamak içerebilir.");

        RuleFor(x => x.Variants)
            .NotNull().WithMessage("En az bir beden eklenmelidir.")
            .NotEmpty().WithMessage("En az bir beden eklenmelidir.")
            .Must(WorkshopProductValidationRules.HasUniqueSizes)
            .WithMessage("Aynı beden birden fazla kez eklenemez.");

        RuleForEach(x => x.Variants).SetValidator(new ProductVariantInputValidator());

        RuleFor(x => x.ImageUrls)
            .NotNull().WithMessage("Görsel listesi geçersiz.")
            .Must(urls => urls is null || urls.Count <= WorkshopProductValidationRules.MaxImages)
            .WithMessage($"En fazla {WorkshopProductValidationRules.MaxImages} görsel eklenebilir.")
            .MustAsync(async (urls, ct) =>
                await WorkshopProductValidationRules.AllProductImagesExistAsync(urls, fileStorage, ct))
            .When(x => x.ImageUrls is { Count: > 0 and <= WorkshopProductValidationRules.MaxImages }, ApplyConditionTo.CurrentValidator)
            .WithMessage("Görsel bulunamadı; yeniden yükleyin.");
    }
}

internal sealed class CreateWorkshopProductCommandHandler(
    IRepository<Product, Guid> productRepository,
    IProductQueries productQueries,
    IUnitOfWork unitOfWork,
    ICatalogCache catalogCache,
    TimeProvider timeProvider) : ICommandHandler<CreateWorkshopProductCommand, Result<WorkshopProductDto>>
{
    public async Task<Result<WorkshopProductDto>> Handle(
        CreateWorkshopProductCommand command,
        CancellationToken cancellationToken)
    {
        var slugResult = await ResolveSlugAsync(command.Name, command.Slug, cancellationToken);
        if (slugResult.IsFailure)
        {
            return Result.Failure<WorkshopProductDto>(slugResult.Error);
        }

        var productResult = Product.Create(
            command.CategoryId,
            command.Name,
            slugResult.Value,
            command.Description,
            command.Price,
            command.GarmentTemplateId,
            timeProvider.GetUtcNow(),
            isActive: true);

        if (productResult.IsFailure)
        {
            return Result.Failure<WorkshopProductDto>(productResult.Error);
        }

        var product = productResult.Value;

        var variantsResult = product.SetVariants(command.Variants.Select(v => (v.Size, v.StockQuantity)));
        if (variantsResult.IsFailure)
        {
            return Result.Failure<WorkshopProductDto>(variantsResult.Error);
        }

        var imagesResult = product.SetImages(command.ImageUrls);
        if (imagesResult.IsFailure)
        {
            return Result.Failure<WorkshopProductDto>(imagesResult.Error);
        }

        productRepository.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        catalogCache.InvalidateProducts();

        return Result.Success(WorkshopProductValidationRules.ToWorkshopDto(product));
    }

    private async Task<Result<string>> ResolveSlugAsync(
        string name,
        string? requestedSlug,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedSlug))
        {
            var trimmed = requestedSlug.Trim();
            if (await productQueries.SlugExistsAsync(trimmed, excludeProductId: null, cancellationToken))
            {
                return Result.Failure<string>(CatalogErrors.SlugAlreadyExists);
            }

            return Result.Success(trimmed);
        }

        var generated = Slug.FromName(name);
        if (generated.IsFailure)
        {
            return Result.Failure<string>(generated.Error);
        }

        var baseSlug = generated.Value.Value;
        var candidate = baseSlug;
        var suffix = 2;

        while (await productQueries.SlugExistsAsync(candidate, excludeProductId: null, cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return Result.Success(candidate);
    }
}
