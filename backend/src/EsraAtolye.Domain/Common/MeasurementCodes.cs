namespace EsraAtolye.Domain.Common;

/// <summary>
/// Ölçü kodları (G6 ortak kararları). İngilizce, küçük harf ve kısa çizgili; sözleşmedeki
/// MeasurementValue.measurementCode değerleriyle aynıdır. Tailoring ve Measurement modüllerinin ortak listesidir.
/// </summary>
public static class MeasurementCodes
{
    public const string Bust = "bust";
    public const string Waist = "waist";
    public const string Hip = "hip";
    public const string ShoulderWidth = "shoulder-width";
    public const string ArmLength = "arm-length";
    public const string Neck = "neck";
    public const string SkirtLength = "skirt-length";
    public const string ShoulderToAnkle = "shoulder-to-ankle";
    public const string ShirtLength = "shirt-length";

    public static readonly IReadOnlyList<string> All =
    [
        Bust,
        Waist,
        Hip,
        ShoulderWidth,
        ArmLength,
        Neck,
        SkirtLength,
        ShoulderToAnkle,
        ShirtLength
    ];

    public static bool IsKnown(string? code) => code is not null && All.Contains(code, StringComparer.Ordinal);
}
