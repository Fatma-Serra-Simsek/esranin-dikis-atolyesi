using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record UpdateWorkshopFabricCommand(
    Guid Id,
    string Name,
    string Type,
    string Color,
    string Composition,
    string StretchLevel,
    string ThicknessLevel,
    string? CareInstructions,
    decimal PricePerMeter,
    decimal StockMeters,
    IReadOnlyList<string> ImageUrls) : ICommand<Result<WorkshopFabricDto>>;

public sealed class UpdateWorkshopFabricCommandValidator : AbstractValidator<UpdateWorkshopFabricCommand>
{
    public UpdateWorkshopFabricCommandValidator(IFileStorage fileStorage)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kumaş adı zorunludur.")
            .MaximumLength(WorkshopFabricValidationRules.MaxNameLength)
            .WithMessage($"Kumaş adı en fazla {WorkshopFabricValidationRules.MaxNameLength} karakter olabilir.");

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("Kumaş türü zorunludur.")
            .MaximumLength(WorkshopFabricValidationRules.MaxTypeLength)
            .WithMessage($"Kumaş türü en fazla {WorkshopFabricValidationRules.MaxTypeLength} karakter olabilir.");

        RuleFor(x => x.Color)
            .NotEmpty().WithMessage("Kumaş rengi zorunludur.")
            .MaximumLength(WorkshopFabricValidationRules.MaxColorLength)
            .WithMessage($"Kumaş rengi en fazla {WorkshopFabricValidationRules.MaxColorLength} karakter olabilir.");

        RuleFor(x => x.Composition)
            .NotEmpty().WithMessage("Kumaş karışımı zorunludur.")
            .MaximumLength(WorkshopFabricValidationRules.MaxCompositionLength)
            .WithMessage($"Kumaş karışımı en fazla {WorkshopFabricValidationRules.MaxCompositionLength} karakter olabilir.");

        RuleFor(x => x.StretchLevel)
            .Must(v => WorkshopFabricValidationRules.TryParseStretchLevel(v, out _))
            .WithMessage("Geçersiz esneme düzeyi. Kullanılabilir değerler: None, Low, Medium, High.");

        RuleFor(x => x.ThicknessLevel)
            .Must(v => WorkshopFabricValidationRules.TryParseThicknessLevel(v, out _))
            .WithMessage("Geçersiz kalınlık düzeyi. Kullanılabilir değerler: Thin, Medium, Thick.");

        RuleFor(x => x.CareInstructions)
            .MaximumLength(WorkshopFabricValidationRules.MaxCareInstructionsLength)
            .WithMessage($"Bakım talimatı en fazla {WorkshopFabricValidationRules.MaxCareInstructionsLength} karakter olabilir.")
            .When(x => x.CareInstructions is not null);

        RuleFor(x => x.PricePerMeter)
            .GreaterThan(0).WithMessage("Metre fiyatı 0'dan büyük olmalıdır.")
            .LessThanOrEqualTo(WorkshopFabricValidationRules.MaxPricePerMeter)
            .WithMessage("Metre fiyatı en fazla 1.000.000 TL olabilir.")
            .Must(WorkshopFabricValidationRules.HasAtMostTwoDecimals)
            .WithMessage("Metre fiyatı en fazla iki ondalık basamak içerebilir.");

        RuleFor(x => x.StockMeters)
            .GreaterThanOrEqualTo(0).WithMessage("Stok metresi negatif olamaz.")
            .LessThanOrEqualTo(WorkshopFabricValidationRules.MaxStockMeters)
            .WithMessage("Stok metresi en fazla 100.000 olabilir.")
            .Must(WorkshopFabricValidationRules.HasAtMostTwoDecimals)
            .WithMessage("Stok metresi en fazla iki ondalık basamak içerebilir.");

        RuleFor(x => x.ImageUrls)
            .NotNull().WithMessage("Görsel listesi geçersiz.")
            .Must(urls => urls is null || urls.Count <= WorkshopFabricValidationRules.MaxImages)
            .WithMessage($"En fazla {WorkshopFabricValidationRules.MaxImages} görsel eklenebilir.")
            .MustAsync(async (urls, ct) =>
                await WorkshopFabricValidationRules.AllFabricImagesExistAsync(urls, fileStorage, ct))
            .When(x => x.ImageUrls is { Count: > 0 and <= WorkshopFabricValidationRules.MaxImages }, ApplyConditionTo.CurrentValidator)
            .WithMessage("Görsel bulunamadı; yeniden yükleyin.");
    }
}

internal sealed class UpdateWorkshopFabricCommandHandler(
    IRepository<Fabric, Guid> fabricRepository,
    IUnitOfWork unitOfWork,
    ICatalogCache catalogCache) : ICommandHandler<UpdateWorkshopFabricCommand, Result<WorkshopFabricDto>>
{
    public async Task<Result<WorkshopFabricDto>> Handle(
        UpdateWorkshopFabricCommand command,
        CancellationToken cancellationToken)
    {
        var fabric = await fabricRepository.GetByIdAsync(command.Id, cancellationToken);
        if (fabric is null)
        {
            return Result.Failure<WorkshopFabricDto>(CatalogErrors.FabricNotFound);
        }

        WorkshopFabricValidationRules.TryParseStretchLevel(command.StretchLevel, out var stretchLevel);
        WorkshopFabricValidationRules.TryParseThicknessLevel(command.ThicknessLevel, out var thicknessLevel);

        var updateResult = fabric.Update(
            command.Name,
            command.Type,
            command.Color,
            command.Composition,
            stretchLevel,
            thicknessLevel,
            command.CareInstructions,
            command.PricePerMeter,
            command.StockMeters);

        if (updateResult.IsFailure)
        {
            return Result.Failure<WorkshopFabricDto>(updateResult.Error);
        }

        var imagesResult = fabric.SetImages(command.ImageUrls);
        if (imagesResult.IsFailure)
        {
            return Result.Failure<WorkshopFabricDto>(imagesResult.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        catalogCache.InvalidateFabrics();

        return Result.Success(WorkshopFabricValidationRules.ToWorkshopDto(fabric));
    }
}
