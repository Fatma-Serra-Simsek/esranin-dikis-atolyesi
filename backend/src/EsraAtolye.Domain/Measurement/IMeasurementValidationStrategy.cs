namespace EsraAtolye.Domain.Measurement;

/// <summary>Modele göre ölçü doğrulama (Strategy; FR-6.2, BR-09). Şablon koduna göre seçilir.</summary>
public interface IMeasurementValidationStrategy
{
    /// <summary>Şablon kodu (SKIRT, DRESS, SHIRT).</summary>
    string TemplateCode { get; }

    /// <summary>Bu modelin ölçü kuralları: ölçü kodu → aralık ve zorunluluk.</summary>
    IReadOnlyDictionary<string, MeasurementSpec> Specs { get; }

    /// <summary>Ölçü kodu → değer (cm). Dönüş: ölçü kodu → Türkçe hata mesajları; boşsa geçerlidir.</summary>
    IReadOnlyDictionary<string, string[]> Validate(IReadOnlyDictionary<string, decimal> values);
}
