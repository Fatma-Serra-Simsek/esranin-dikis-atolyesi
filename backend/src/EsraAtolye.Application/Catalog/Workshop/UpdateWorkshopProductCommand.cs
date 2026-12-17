using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record UpdateWorkshopProductCommand(
    Guid Id,
    Guid CategoryId,
    string Name,
    string? Slug,
    string? Description,
    decimal Price,
    Guid? GarmentTemplateId,
    IReadOnlyList<ProductVariantInput> Variants,
    IReadOnlyList<string> ImageUrls) : ICommand<Result<WorkshopProductDto>>;

public sealed class UpdateWorkshopProductCommandValidator : AbstractValidator<UpdateWorkshopProductCommand>
{
    public UpdateWorkshopProductCommandValidator(IProductQueries productQueries, IFileStorage fileStorage)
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

internal sealed class UpdateWorkshopProductCommandHandler(
    IRepository<Product, Guid> productRepository,
    IProductQueries productQueries,
    IUnitOfWork unitOfWork,
    ICatalogCache catalogCache) : ICommandHandler<UpdateWorkshopProductCommand, Result<WorkshopProductDto>>
{
    public async Task<Result<WorkshopProductDto>> Handle(
        UpdateWorkshopProductCommand command,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(command.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure<WorkshopProductDto>(CatalogErrors.ProductNotFound);
        }

        if (!string.IsNullOrWhiteSpace(command.Slug))
        {
            var requestedSlug = command.Slug.Trim();
            if (!string.Equals(product.Slug.Value, requestedSlug, StringComparison.Ordinal))
            {
                if (await productQueries.SlugExistsAsync(requestedSlug, excludeProductId: product.Id, cancellationToken))
                {
                    return Result.Failure<WorkshopProductDto>(CatalogErrors.SlugAlreadyExists);
                }

                var slugResult = product.UpdateSlug(requestedSlug);
                if (slugResult.IsFailure)
                {
                    return Result.Failure<WorkshopProductDto>(slugResult.Error);
                }
            }
        }

        var updateResult = product.Update(
            command.CategoryId,
            command.Name,
            command.Description,
            command.Price,
            command.GarmentTemplateId);

        if (updateResult.IsFailure)
        {
            return Result.Failure<WorkshopProductDto>(updateResult.Error);
        }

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

        await unitOfWork.SaveChangesAsync(cancellationToken);
        catalogCache.InvalidateProducts();

        return Result.Success(WorkshopProductValidationRules.ToWorkshopDto(product));
    }
}
