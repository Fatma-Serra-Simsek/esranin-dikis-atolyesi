using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Measurement;
using FluentValidation;

namespace EsraAtolye.Application.Measurement;

public sealed record MeasurementValueDto(string MeasurementCode, decimal ValueCm);

public sealed record MeasurementProfileDto(
    Guid Id,
    string Name,
    IReadOnlyList<MeasurementValueDto> Values,
    DateTimeOffset UpdatedAt)
{
    public static MeasurementProfileDto FromEntity(MeasurementProfile profile) =>
        new(
            profile.Id,
            profile.Name,
            profile.Values
                .OrderBy(v => IndexOf(v.MeasurementCode))
                .Select(v => new MeasurementValueDto(v.MeasurementCode, v.ValueCm))
                .ToArray(),
            profile.UpdatedAt);

    private static int IndexOf(string code)
    {
        var index = MeasurementCodes.All.ToList().IndexOf(code);
        return index < 0 ? int.MaxValue : index;
    }
}

public interface IMeasurementProfileRepository
{
    Task<MeasurementProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(MeasurementProfile profile);

    /// <summary>
    /// Değişiklikleri kaydeder. Aynı kullanıcının profili ya da aynı ölçü bu arada eşzamanlı bir istekle eklendiyse
    /// (benzersizlik ihlali) kaydetmez ve false döner; çağıran izlemeyi temizleyip yeniden dener.
    /// </summary>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed record GetMeasurementProfileQuery(Guid UserId) : IQuery<Result<MeasurementProfileDto>>;

internal sealed class GetMeasurementProfileQueryHandler(IMeasurementProfileRepository repository)
    : IQueryHandler<GetMeasurementProfileQuery, Result<MeasurementProfileDto>>
{
    public async Task<Result<MeasurementProfileDto>> Handle(
        GetMeasurementProfileQuery query,
        CancellationToken cancellationToken)
    {
        var profile = await repository.GetByUserIdAsync(query.UserId, cancellationToken);
        return profile is null
            ? Result.Failure<MeasurementProfileDto>(MeasurementErrors.ProfileNotFound)
            : Result.Success(MeasurementProfileDto.FromEntity(profile));
    }
}

/// <summary>Profili oluşturur ya da birleştirir: gönderilen kodlar eklenir ya da güncellenir, gönderilmeyenler silinmez.</summary>
public sealed record SaveMeasurementProfileCommand(
    Guid UserId,
    string? Name,
    IReadOnlyList<MeasurementValueDto>? Values) : ICommand<Result<MeasurementProfileDto>>;

internal sealed class SaveMeasurementProfileCommandValidator : AbstractValidator<SaveMeasurementProfileCommand>
{
    public SaveMeasurementProfileCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();

        RuleFor(x => x.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Profil adı boş olamaz.")
            .Must(name => name is null || name.Trim().Length <= MeasurementProfile.MaxNameLength)
            .WithMessage($"Profil adı en fazla {MeasurementProfile.MaxNameLength} karakter olabilir.");

        RuleFor(x => x.Values)
            .Must(values => values is { Count: > 0 })
            .WithMessage("En az bir ölçü girin.");

        RuleFor(x => x.Values).Custom((values, context) =>
        {
            if (values is null)
            {
                return;
            }

            foreach (var group in values.GroupBy(v => v.MeasurementCode ?? string.Empty, StringComparer.Ordinal))
            {
                if (!MeasurementCodes.IsKnown(group.Key))
                {
                    context.AddFailure("values", $"Bilinmeyen ölçü kodu: {group.Key}.");
                }
                else if (group.Count() > 1)
                {
                    context.AddFailure($"values.{group.Key}", "Aynı ölçü birden fazla gönderildi.");
                }
            }
        });
    }
}

internal sealed class SaveMeasurementProfileCommandHandler(
    IMeasurementProfileRepository repository,
    IMeasurementValidator measurementValidator,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SaveMeasurementProfileCommand, Result<MeasurementProfileDto>>
{
    public async Task<Result<MeasurementProfileDto>> Handle(
        SaveMeasurementProfileCommand command,
        CancellationToken cancellationToken)
    {
        var values = command.Values!.ToDictionary(v => v.MeasurementCode, v => v.ValueCm, StringComparer.Ordinal);

        // Aynı kullanıcının eşzamanlı ilk PUT'u benzersiz user_id'ye takılırsa bir kez yeniden denenir:
        // ikinci denemede profil artık vardır ve istek ona birleştirilir.
        const int maxAttempts = 2;
        for (var attempt = 1; ; attempt++)
        {
            if (attempt > 1)
            {
                unitOfWork.ClearTracker();
            }

            var profile = await repository.GetByUserIdAsync(command.UserId, cancellationToken);
            var current = profile?.Values.ToDictionary(v => v.MeasurementCode, v => v.ValueCm, StringComparer.Ordinal);

            var validation = measurementValidator.ValidateProfile(values, current);
            if (validation.IsFailure)
            {
                return Result.Failure<MeasurementProfileDto>(validation.Error);
            }

            var now = timeProvider.GetUtcNow();
            if (profile is null)
            {
                profile = MeasurementProfile.Create(command.UserId, command.Name!, now);
                repository.Add(profile);
            }
            else
            {
                profile.Rename(command.Name!, now);
            }

            profile.Upsert(values, now);

            if (attempt < maxAttempts)
            {
                if (!await repository.TrySaveChangesAsync(cancellationToken))
                {
                    continue;
                }
            }
            else
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return Result.Success(MeasurementProfileDto.FromEntity(profile));
        }
    }
}
