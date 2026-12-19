namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Koşullu zorunlu ölçü: bir seçenek seçildiğinde istenen ölçü (ör. elbisede uzun kol → kol boyu).
/// Sözleşmede ve template_measurements'ta bu ölçüler isRequired: false görünür; kuralı Builder uygular.
/// </summary>
public sealed record ConditionalMeasurementRule(OptionGroup Group, string OptionCode, string MeasurementCode, string Message);
