using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.UnitTests.Tailoring;

/// <summary>Birim testleri için G6 ortak kararlarındaki seçenek tablosuyla kurulmuş şablonlar.</summary>
internal static class TestTemplates
{
    public static GarmentTemplate Skirt() => Build(TemplateCodes.Skirt, "Etek",
    [
        (OptionGroup.Length, ["mini", "midi", "maxi"]),
        (OptionGroup.Pocket, ["no-pocket", "side-pocket"]),
        (OptionGroup.Closure, ["zipper", "buttons"])
    ]);

    public static GarmentTemplate Dress() => Build(TemplateCodes.Dress, "Elbise",
    [
        (OptionGroup.Collar, ["round-neck", "v-neck", "square-neck"]),
        (OptionGroup.Sleeve, ["short-sleeve", "long-sleeve", "sleeveless"]),
        (OptionGroup.Length, ["mini", "midi", "maxi"]),
        (OptionGroup.Pocket, ["no-pocket", "side-pocket"]),
        (OptionGroup.Closure, ["zipper", "buttons"])
    ]);

    public static GarmentTemplate Shirt() => Build(TemplateCodes.Shirt, "Gömlek",
    [
        (OptionGroup.Collar, ["classic-collar", "mandarin-collar", "camp-collar"]),
        (OptionGroup.Sleeve, ["short-sleeve", "three-quarter-sleeve", "long-sleeve"]),
        (OptionGroup.Length, ["regular", "cropped", "tunic"]),
        (OptionGroup.Pocket, ["no-pocket", "chest-pocket"]),
        (OptionGroup.Closure, ["buttons", "hidden-placket"])
    ]);

    public static Guid Option(GarmentTemplate template, OptionGroup group, string code) =>
        template.Options.Single(o => o.Group == group && o.Code == code).Id;

    /// <summary>Her gruptan ilk seçenek (sihirbazın varsayılanları).</summary>
    public static IReadOnlyList<Guid> Defaults(GarmentTemplate template) =>
        template.AllowedOptionGroups
            .Select(group => template.Options.First(o => o.Group == group).Id)
            .ToArray();

    private static GarmentTemplate Build(string code, string name, (OptionGroup Group, string[] Codes)[] groups)
    {
        var template = GarmentTemplateFactory.Create(code, name).Value;
        foreach (var (group, codes) in groups)
        {
            foreach (var optionCode in codes)
            {
                template.AddOption(group, optionCode, optionCode);
            }
        }

        template.SyncMeasurements();
        return template;
    }
}
