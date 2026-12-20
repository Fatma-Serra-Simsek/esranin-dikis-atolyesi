using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Measurement;

namespace EsraAtolye.Application.Measurement;

/// <summary>
/// Ölçü doğrulaması. Tailoring teklif talebinde bu arayüzü kullanır; Measurement'ın domain sınıflarına dokunmaz.
/// Hatalar ValidationError ile döner; anahtarlar alan adıyla başlar (profil: values.waist, talep: measurements.waist).
/// </summary>
public interface IMeasurementValidator
{
    /// <summary>Şablon koduna göre stratejiyi seçer: eksik zorunlu, modele ait olmayan, aralık dışı ölçü ve oran.</summary>
    Result ValidateForTemplate(string templateCode, IReadOnlyDictionary<string, decimal> values);

    /// <summary>
    /// Yalnızca aralık ve oran kuralları; profil bir modele bağlı olmadığı için her ölçünün üç modeldeki en geniş aralığı kullanılır.
    /// Aralık gönderilen ölçülere, oran ise <paramref name="current"/> ile birleşmiş değerlere uygulanır (PUT birleştirir).
    /// </summary>
    Result ValidateProfile(
        IReadOnlyDictionary<string, decimal> values,
        IReadOnlyDictionary<string, decimal>? current = null);
}

internal sealed class MeasurementValidator : IMeasurementValidator
{
    public const string TemplateKeyPrefix = "measurements";
    public const string ProfileKeyPrefix = "values";

    private readonly IReadOnlyDictionary<string, IMeasurementValidationStrategy> _strategies;
    private readonly IReadOnlyDictionary<string, MeasurementRange> _widestRanges;

    public MeasurementValidator(IEnumerable<IMeasurementValidationStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        _strategies = strategies.ToDictionary(s => s.TemplateCode, StringComparer.Ordinal);
        _widestRanges = _strategies.Values
            .SelectMany(s => s.Specs)
            .GroupBy(spec => spec.Key, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(spec => spec.Value.Range).Aggregate(MeasurementRange.Widest),
                StringComparer.Ordinal);
    }

    public Result ValidateForTemplate(string templateCode, IReadOnlyDictionary<string, decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (!_strategies.TryGetValue(templateCode, out var strategy))
        {
            throw new InvalidOperationException($"'{templateCode}' şablonu için ölçü stratejisi tanımlı değil.");
        }

        return ToResult(strategy.Validate(values), TemplateKeyPrefix);
    }

    public Result ValidateProfile(
        IReadOnlyDictionary<string, decimal> values,
        IReadOnlyDictionary<string, decimal>? current = null)
    {
        ArgumentNullException.ThrowIfNull(values);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var (code, value) in values)
        {
            if (!_widestRanges.TryGetValue(code, out var range))
            {
                errors[code] = ["Bilinmeyen ölçü kodu."];
                continue;
            }

            var message = MeasurementValueRules.CheckValue(code, value, range);
            if (message is not null)
            {
                errors[code] = [message];
            }
        }

        if (!errors.ContainsKey(MeasurementCodes.Waist))
        {
            var merged = new Dictionary<string, decimal>(current ?? new Dictionary<string, decimal>(), StringComparer.Ordinal);
            foreach (var (code, value) in values)
            {
                merged[code] = value;
            }

            var ratioMessage = MeasurementValueRules.CheckRatios(merged);
            if (ratioMessage is not null)
            {
                errors[MeasurementCodes.Waist] = [ratioMessage];
            }
        }

        return ToResult(errors, ProfileKeyPrefix);
    }

    private static Result ToResult(IReadOnlyDictionary<string, string[]> errors, string prefix) =>
        errors.Count == 0
            ? Result.Success()
            : Result.Failure(new ValidationError(errors.ToDictionary(e => $"{prefix}.{e.Key}", e => e.Value)));
}
