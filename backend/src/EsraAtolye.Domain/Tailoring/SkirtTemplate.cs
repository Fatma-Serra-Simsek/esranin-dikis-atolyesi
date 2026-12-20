using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Etek. Yaka ve kol grubu yoktur.</summary>
public sealed class SkirtTemplate : GarmentTemplate
{
    private static readonly IReadOnlyList<OptionGroup> Groups =
        [OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure];

    private static readonly IReadOnlyDictionary<string, bool> Rules = new Dictionary<string, bool>
    {
        [MeasurementCodes.Waist] = true,
        [MeasurementCodes.Hip] = true,
        [MeasurementCodes.SkirtLength] = true
    };

    private SkirtTemplate()
    {
    }

    internal SkirtTemplate(Guid id, string name) : base(id, TemplateCodes.Skirt, name)
    {
    }

    public override IReadOnlyList<OptionGroup> AllowedOptionGroups => Groups;

    public override IReadOnlyDictionary<string, bool> MeasurementRules => Rules;
}
