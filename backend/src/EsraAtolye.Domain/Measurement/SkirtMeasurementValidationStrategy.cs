using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>Etek ölçüleri (G6 ortak kararları; aralıklar modele göre, BR-09).</summary>
public sealed class SkirtMeasurementValidationStrategy : MeasurementValidationStrategyBase
{
    // Measurement, Tailoring'in domain sınıflarını kullanmaz; şablon kodu sözleşmedeki değerdir.
    public override string TemplateCode => "SKIRT";

    public override IReadOnlyDictionary<string, MeasurementSpec> Specs { get; } =
        new Dictionary<string, MeasurementSpec>(StringComparer.Ordinal)
        {
            [MeasurementCodes.Waist] = Required(58m, 118m),
            [MeasurementCodes.Hip] = Required(82m, 144m),
            [MeasurementCodes.SkirtLength] = Required(30m, 120m)
        };
}
