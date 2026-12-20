namespace EsraAtolye.Domain.Tailoring;

/// <summary>Tasarımda ve siparişte bir ölçü değeri (cm). Tailoring, Measurement modülünün domain sınıflarını kullanmaz.</summary>
public sealed record MeasurementEntry(string Code, decimal ValueCm);
