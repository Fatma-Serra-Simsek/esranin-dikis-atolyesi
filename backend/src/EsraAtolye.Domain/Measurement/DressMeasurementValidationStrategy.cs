using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>Elbise ölçüleri. Kol boyu uzun kolda zorunludur (Builder denetler); burada isteğe bağlıdır.</summary>
public sealed class DressMeasurementValidationStrategy : MeasurementValidationStrategyBase
{
    public override string TemplateCode => "DRESS";

    public override IReadOnlyDictionary<string, MeasurementSpec> Specs { get; } =
        new Dictionary<string, MeasurementSpec>(StringComparer.Ordinal)
        {
            [MeasurementCodes.Bust] = Required(76m, 134m),
            [MeasurementCodes.Waist] = Required(58m, 118m),
            [MeasurementCodes.Hip] = Required(82m, 144m),
            [MeasurementCodes.ShoulderWidth] = Required(30m, 55m),
            [MeasurementCodes.ArmLength] = Optional(40m, 80m),
            [MeasurementCodes.ShoulderToAnkle] = Required(110m, 165m)
        };
}
