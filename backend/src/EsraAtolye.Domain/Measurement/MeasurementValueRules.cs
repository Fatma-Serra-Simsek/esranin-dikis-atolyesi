using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>Stratejilerin ve profil doğrulamasının ortak kuralları: aralık, 0,1 hassasiyet ve oranlar (BR-09).</summary>
public static class MeasurementValueRules
{
    /// <summary>Bel, göğüs çevresinden bu kadar cm'den fazla büyük olamaz (g5-18 tasarım kararı 8; eşik Esra'nın onayını bekliyor).</summary>
    public const decimal MaxWaistOverBustCm = 20m;

    /// <summary>Bel, kalça çevresinin bu katından büyük olamaz.</summary>
    public const decimal MaxWaistToHipRatio = 1.2m;

    public const string WaistOverBustMessage =
        "Bel ölçünüz göğüs ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.";

    public const string WaistOverHipMessage =
        "Bel ölçünüz kalça ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.";

    /// <summary>Tek bir değeri denetler; hata yoksa null döner.</summary>
    public static string? CheckValue(string code, decimal value, MeasurementRange range)
    {
        ArgumentNullException.ThrowIfNull(range);

        if (!range.Contains(value))
        {
            return $"{MeasurementNames.Of(code)} {Format(range.Min)} ile {Format(range.Max)} cm arasında olmalı. Yazdığınız değeri kontrol edin.";
        }

        if (decimal.Round(value, 1) != value)
        {
            return $"{MeasurementNames.Of(code)} en fazla bir ondalık basamakla yazılmalı (ör. 72,5).";
        }

        return null;
    }

    /// <summary>Oran kurallarını denetler; kural yalnızca iki ölçü de girilmişse uygulanır. Hata bel ölçüsüne yazılır.</summary>
    public static string? CheckRatios(IReadOnlyDictionary<string, decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (!values.TryGetValue(MeasurementCodes.Waist, out var waist))
        {
            return null;
        }

        if (values.TryGetValue(MeasurementCodes.Bust, out var bust) && waist > bust + MaxWaistOverBustCm)
        {
            return WaistOverBustMessage;
        }

        if (values.TryGetValue(MeasurementCodes.Hip, out var hip) && waist > hip * MaxWaistToHipRatio)
        {
            return WaistOverHipMessage;
        }

        return null;
    }

    // Türkçe ondalık ayırıcı (82,5); kültür verisine bağlı kalmamak için sabit biçimle yazılır.
    private static string Format(decimal value) =>
        value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
