using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>
/// Stratejilerin ortak temel sınıfı: eksik zorunlu ölçü, modele ait olmayan ölçü, aralık dışı değer ve oran.
/// Koşullu zorunlu ölçüler (uzun kolda kol boyu, tunikte kalça) seçenekleri bilen Builder'ın işidir.
/// </summary>
public abstract class MeasurementValidationStrategyBase : IMeasurementValidationStrategy
{
    public const string NotUsedInModelMessage = "Bu ölçü bu modelde kullanılmıyor.";

    public abstract string TemplateCode { get; }

    public abstract IReadOnlyDictionary<string, MeasurementSpec> Specs { get; }

    public IReadOnlyDictionary<string, string[]> Validate(IReadOnlyDictionary<string, decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        foreach (var (code, spec) in Specs)
        {
            if (spec.IsRequired && !values.ContainsKey(code))
            {
                errors[code] = [$"{MeasurementNames.Of(code)} zorunlu."];
            }
        }

        foreach (var (code, value) in values)
        {
            if (!Specs.TryGetValue(code, out var spec))
            {
                errors[code] = [NotUsedInModelMessage];
                continue;
            }

            var message = MeasurementValueRules.CheckValue(code, value, spec.Range);
            if (message is not null)
            {
                errors[code] = [message];
            }
        }

        if (!errors.ContainsKey(MeasurementCodes.Waist))
        {
            var ratioMessage = MeasurementValueRules.CheckRatios(values);
            if (ratioMessage is not null)
            {
                errors[MeasurementCodes.Waist] = [ratioMessage];
            }
        }

        return errors;
    }

    protected static MeasurementSpec Required(decimal min, decimal max) => new(new MeasurementRange(min, max), true);

    protected static MeasurementSpec Optional(decimal min, decimal max) => new(new MeasurementRange(min, max), false);
}
