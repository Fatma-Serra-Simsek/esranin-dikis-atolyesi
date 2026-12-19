using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Gömlek. Kalça çevresi yalnızca tunik boyda zorunludur (koşullu); burada isteğe bağlı görünür.</summary>
public sealed class ShirtTemplate : GarmentTemplate
{
    private static readonly IReadOnlyList<OptionGroup> Groups =
        [OptionGroup.Collar, OptionGroup.Sleeve, OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure];

    private static readonly IReadOnlyDictionary<string, bool> Rules = new Dictionary<string, bool>
    {
        [MeasurementCodes.Bust] = true,
        [MeasurementCodes.Waist] = true,
        [MeasurementCodes.Hip] = false,
        [MeasurementCodes.ShoulderWidth] = true,
        [MeasurementCodes.ArmLength] = true,
        [MeasurementCodes.Neck] = false,
        [MeasurementCodes.ShirtLength] = true
    };

    private static readonly IReadOnlyList<ConditionalMeasurementRule> Conditional =
    [
        new(OptionGroup.Length, "tunic", MeasurementCodes.Hip, "Tunik boy seçtiğiniz için kalça çevresi zorunlu.")
    ];

    private ShirtTemplate()
    {
    }

    internal ShirtTemplate(Guid id, string name) : base(id, TemplateCodes.Shirt, name)
    {
    }

    public override IReadOnlyList<OptionGroup> AllowedOptionGroups => Groups;

    public override IReadOnlyDictionary<string, bool> MeasurementRules => Rules;

    public override IReadOnlyList<ConditionalMeasurementRule> ConditionalMeasurementRules => Conditional;
}
