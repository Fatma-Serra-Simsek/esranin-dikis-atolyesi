using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>Gömlek ölçüleri. Kalça çevresi tunikte zorunludur (Builder denetler); burada isteğe bağlıdır.</summary>
public sealed class ShirtMeasurementValidationStrategy : MeasurementValidationStrategyBase
{
    public override string TemplateCode => "SHIRT";

    public override IReadOnlyDictionary<string, MeasurementSpec> Specs { get; } =
        new Dictionary<string, MeasurementSpec>(StringComparer.Ordinal)
        {
            [MeasurementCodes.Bust] = Required(76m, 134m),
            [MeasurementCodes.Waist] = Required(58m, 118m),
            [MeasurementCodes.Hip] = Optional(82m, 144m),
            [MeasurementCodes.ShoulderWidth] = Required(30m, 55m),
            [MeasurementCodes.ArmLength] = Required(40m, 80m),
            [MeasurementCodes.Neck] = Optional(28m, 55m),
            [MeasurementCodes.ShirtLength] = Required(50m, 100m)
        };
}
