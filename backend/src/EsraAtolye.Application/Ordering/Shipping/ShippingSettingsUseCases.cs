using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Shipping;

public sealed record ShippingSettingsDto(decimal ShippingFee, decimal? FreeShippingThreshold, DateTimeOffset UpdatedAt);

/// <summary>ordering.shipping_settings'in tek satırı. İlk satır yapılandırmadaki değerlerle bir kez oluşturulur (g7-04).</summary>
public interface IShippingSettingsRepository
{
    /// <summary>İzlenen satır; yoksa yapılandırmadan oluşturulup eklenir (çağıranın SaveChanges'ıyla yazılır).</summary>
    Task<ShippingSettings> GetOrCreateAsync(DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Okuma önbelleğini siler; güncellemeden sonra çağrılır.</summary>
    void InvalidateCache();
}

public sealed record GetShippingSettingsQuery : IQuery<Result<ShippingSettingsDto>>;

internal sealed class GetShippingSettingsQueryHandler(
    IShippingSettingsRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IQueryHandler<GetShippingSettingsQuery, Result<ShippingSettingsDto>>
{
    public async Task<Result<ShippingSettingsDto>> Handle(GetShippingSettingsQuery query, CancellationToken cancellationToken)
    {
        var settings = await repository.GetOrCreateAsync(timeProvider.GetUtcNow(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(ShippingSettingsMapper.ToDto(settings));
    }
}

public sealed record UpdateShippingSettingsCommand(Guid ChangedBy, decimal ShippingFee, decimal? FreeShippingThreshold)
    : ICommand<Result<ShippingSettingsDto>>;

internal sealed class UpdateShippingSettingsCommandValidator : AbstractValidator<UpdateShippingSettingsCommand>
{
    public UpdateShippingSettingsCommandValidator()
    {
        RuleFor(x => x.ChangedBy).NotEmpty();
        RuleFor(x => x.ShippingFee)
            .InclusiveBetween(0m, ShippingSettings.MaxShippingFee).WithMessage("Kargo ücreti 0 ile 10.000 TL arasında olmalı.")
            .Must(HasAtMostTwoDecimals).WithMessage("Kargo ücreti en fazla iki ondalık basamak içerebilir.");
        RuleFor(x => x.FreeShippingThreshold)
            .Must(t => t is null || (t > 0m && t <= ShippingSettings.MaxFreeShippingThreshold))
            .WithMessage("Ücretsiz kargo eşiği 0'dan büyük ve en fazla 1.000.000 TL olmalı.")
            .Must(t => t is null || HasAtMostTwoDecimals(t.Value))
            .WithMessage("Ücretsiz kargo eşiği en fazla iki ondalık basamak içerebilir.");
    }

    private static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;
}

internal sealed class UpdateShippingSettingsCommandHandler(
    IShippingSettingsRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateShippingSettingsCommand, Result<ShippingSettingsDto>>
{
    public async Task<Result<ShippingSettingsDto>> Handle(UpdateShippingSettingsCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var settings = await repository.GetOrCreateAsync(now, cancellationToken);
        var result = settings.Update(command.ShippingFee, command.FreeShippingThreshold, command.ChangedBy, now);
        if (result.IsFailure)
        {
            return Result.Failure<ShippingSettingsDto>(result.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        repository.InvalidateCache();
        return Result.Success(ShippingSettingsMapper.ToDto(settings));
    }
}

internal static class ShippingSettingsMapper
{
    public static ShippingSettingsDto ToDto(ShippingSettings settings) =>
        new(settings.ShippingFee, settings.FreeShippingThreshold, settings.UpdatedAt);
}
