using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Elbise. Kol boyu yalnızca uzun kolda zorunludur (koşullu); burada isteğe bağlı görünür.</summary>
public sealed class DressTemplate : GarmentTemplate
{
    private static readonly IReadOnlyList<OptionGroup> Groups =
        [OptionGroup.Collar, OptionGroup.Sleeve, OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure];

    private static readonly IReadOnlyDictionary<string, bool> Rules = new Dictionary<string, bool>
    {
        [MeasurementCodes.Bust] = true,
        [MeasurementCodes.Waist] = true,
        [MeasurementCodes.Hip] = true,
        [MeasurementCodes.ShoulderWidth] = true,
        [MeasurementCodes.ArmLength] = false,
        [MeasurementCodes.ShoulderToAnkle] = true
    };

    private DressTemplate()
    {
    }

    internal DressTemplate(Guid id, string name) : base(id, TemplateCodes.Dress, name)
    {
    }

    public override IReadOnlyList<OptionGroup> AllowedOptionGroups => Groups;

    public override IReadOnlyDictionary<string, bool> MeasurementRules => Rules;
}
