namespace EsraAtolye.Domain.Tailoring;

/// <summary>Seçenek gruplarının Türkçe adları (G6 ortak kararları: Yaka, Kol, Boy, Cep, Kapama).</summary>
public static class OptionGroupNames
{
    private static readonly IReadOnlyDictionary<OptionGroup, string> Names = new Dictionary<OptionGroup, string>
    {
        [OptionGroup.Collar] = "Yaka",
        [OptionGroup.Sleeve] = "Kol",
        [OptionGroup.Length] = "Boy",
        [OptionGroup.Pocket] = "Cep",
        [OptionGroup.Closure] = "Kapama"
    };

    public static string Of(OptionGroup group) => Names[group];
}
