namespace EsraAtolye.Domain.Tailoring;

/// <summary>CustomDesignBuilder.Build() sonucu: tasarım ve ölçü listesi.</summary>
public sealed record BuiltDesign(CustomDesign Design, IReadOnlyList<MeasurementEntry> Measurements);
