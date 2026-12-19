namespace EsraAtolye.Domain.Common;

/// <summary>
/// Ölçü kodunun Türkçe adı (G6 ortak kararlarındaki ölçü tablosu). Measurement'ın hata mesajları ve
/// Tailoring'deki CustomDesignBuilder kullandığı için ortak listenin (MeasurementCodes) yanında durur.
/// </summary>
public static class MeasurementNames
{
    private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [MeasurementCodes.Bust] = "Göğüs çevresi",
        [MeasurementCodes.Waist] = "Bel çevresi",
        [MeasurementCodes.Hip] = "Kalça çevresi",
        [MeasurementCodes.ShoulderWidth] = "Omuz genişliği",
        [MeasurementCodes.ArmLength] = "Kol boyu",
        [MeasurementCodes.Neck] = "Boyun çevresi",
        [MeasurementCodes.SkirtLength] = "Etek boyu",
        [MeasurementCodes.ShoulderToAnkle] = "Boy (omuzdan ayak bileğine)",
        [MeasurementCodes.ShirtLength] = "Gömlek boyu"
    };

    public static string Of(string code) => Names.TryGetValue(code, out var name) ? name : code;
}
