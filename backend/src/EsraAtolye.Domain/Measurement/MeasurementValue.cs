namespace EsraAtolye.Domain.Measurement;

/// <summary>Profildeki bir ölçü değeri (measurement_values); birincil anahtar (profile_id, measurement_code).</summary>
public sealed class MeasurementValue
{
    private MeasurementValue()
    {
    }

    internal MeasurementValue(Guid profileId, string measurementCode, decimal valueCm)
    {
        ProfileId = profileId;
        MeasurementCode = measurementCode;
        ValueCm = valueCm;
    }

    public Guid ProfileId { get; private set; }

    public string MeasurementCode { get; private set; } = string.Empty;

    public decimal ValueCm { get; private set; }

    internal void Change(decimal valueCm) => ValueCm = valueCm;
}
