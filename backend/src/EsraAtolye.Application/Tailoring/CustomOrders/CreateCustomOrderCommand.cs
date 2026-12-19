using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;
using OrderingErrors = EsraAtolye.Domain.Ordering.OrderingErrors;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Teklif talebi (createCustomOrder; FR-5.1, FR-5.2). Ölçüler ve adres sipariş anındaki haliyle kopyalanır.</summary>
public sealed record CreateCustomOrderCommand(
    Guid UserId,
    Guid TemplateId,
    Guid FabricId,
    Guid AddressId,
    IReadOnlyList<Guid>? OptionIds,
    IReadOnlyList<MeasurementValueDto>? Measurements) : ICommand<Result<CustomOrderDetailDto>>;

internal sealed class CreateCustomOrderCommandValidator : AbstractValidator<CreateCustomOrderCommand>
{
    public CreateCustomOrderCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.TemplateId).NotEmpty().WithMessage("Model seçilmedi.");
        RuleFor(x => x.FabricId).NotEmpty().WithMessage("Kumaş seçilmedi.");
        RuleFor(x => x.AddressId).NotEmpty().WithMessage("Teslimat adresi seçilmedi.");

        // BR-07: en az bir özelleştirme (sözleşme: optionIds minItems 1).
        RuleFor(x => x.OptionIds)
            .Must(ids => ids is { Count: > 0 })
            .WithMessage("En az bir seçenek seçin.");

        RuleFor(x => x.Measurements)
            .Must(values => values is { Count: > 0 })
            .WithMessage("Ölçülerinizi girin.");

        RuleFor(x => x.Measurements).Custom((values, context) =>
        {
            if (values is null)
            {
                return;
            }

            foreach (var group in values.GroupBy(v => v.MeasurementCode, StringComparer.Ordinal).Where(g => g.Count() > 1))
            {
                context.AddFailure($"measurements.{group.Key}", "Aynı ölçü birden fazla gönderildi.");
            }
        });
    }
}

internal sealed class CreateCustomOrderCommandHandler(
    IGarmentTemplateRepository templateRepository,
    IFabricLookup fabricLookup,
    IAddressLookup addressLookup,
    IMeasurementValidator measurementValidator,
    ICustomOrderNumberGenerator numberGenerator,
    ICustomDesignRepository designRepository,
    ICustomOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateCustomOrderCommand, Result<CustomOrderDetailDto>>
{
    public const string OutOfStockMessage = "Bu kumaş şu an stokta yok.";

    public async Task<Result<CustomOrderDetailDto>> Handle(
        CreateCustomOrderCommand command,
        CancellationToken cancellationToken)
    {
        // 1. Şablon
        var template = await templateRepository.GetByIdAsync(command.TemplateId, cancellationToken);
        if (template is null)
        {
            return Result.Failure<CustomOrderDetailDto>(TailoringErrors.TemplateNotFound);
        }

        // 2. Kumaş: satışta değilse 404 (katalogdaki gibi), stokta değilse 400 (sözleşmede bu uç için 409 yok).
        var fabric = await fabricLookup.GetAsync(command.FabricId, cancellationToken);
        if (fabric is null || !fabric.IsActive)
        {
            return Result.Failure<CustomOrderDetailDto>(CatalogErrors.FabricNotFound);
        }

        if (!fabric.IsInStock)
        {
            return Result.Failure<CustomOrderDetailDto>(Field(CustomDesignBuilder.FabricIdKey, OutOfStockMessage));
        }

        // 3. Adres
        var address = await addressLookup.GetForUserAsync(command.AddressId, command.UserId, cancellationToken);
        if (address is null)
        {
            return Result.Failure<CustomOrderDetailDto>(OrderingErrors.AddressNotFound);
        }

        // 4. Tasarım (Builder)
        var now = timeProvider.GetUtcNow();
        var measurements = command.Measurements!
            .Select(m => new MeasurementEntry(m.MeasurementCode, m.ValueCm))
            .ToArray();
        var builder = new CustomDesignBuilder(command.UserId, now)
            .WithTemplate(template)
            .WithFabric(fabric.Id)
            .WithMeasurements(measurements);
        foreach (var optionId in command.OptionIds!)
        {
            builder.WithOption(optionId);
        }

        var built = builder.Build();
        if (built.IsFailure)
        {
            // Builder yalnızca DesignValidationError döndürür; başka bir hata gelirse olduğu gibi iletilir.
            return built.Error is DesignValidationError designError
                ? Result.Failure<CustomOrderDetailDto>(new ValidationError(designError.Errors))
                : Result.Failure<CustomOrderDetailDto>(built.Error);
        }

        // 5. Ölçüler (Strategy)
        var measurementResult = measurementValidator.ValidateForTemplate(
            template.Code,
            measurements.ToDictionary(m => m.Code, m => m.ValueCm, StringComparer.Ordinal));
        if (measurementResult.IsFailure)
        {
            return Result.Failure<CustomOrderDetailDto>(measurementResult.Error);
        }

        // 6. Sipariş: tasarım ve sipariş tek SaveChanges'ta kaydedilir.
        var orderNo = await numberGenerator.NextAsync(cancellationToken);
        var shippingAddress = ShippingAddress.Create(
            address.FullName,
            address.Phone,
            address.City,
            address.District,
            address.AddressLine);
        var design = built.Value.Design;
        var order = CustomOrder.Create(orderNo, command.UserId, design, built.Value.Measurements, shippingAddress, now);

        designRepository.Add(design);
        orderRepository.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(CustomOrderMapper.ToDetail(order, design, template, fabric.Name));
    }

    private static ValidationError Field(string key, string message) =>
        new(new Dictionary<string, string[]> { [key] = [message] });
}
