namespace EsraAtolye.Domain.Tailoring;

/// <summary>Şablonun istediği ölçü (template_measurements); birincil anahtar (template_id, measurement_code).</summary>
public sealed class TemplateMeasurement
{
    private TemplateMeasurement()
    {
    }

    internal TemplateMeasurement(Guid templateId, string measurementCode, bool isRequired)
    {
        TemplateId = templateId;
        MeasurementCode = measurementCode;
        IsRequired = isRequired;
    }

    public Guid TemplateId { get; private set; }

    public string MeasurementCode { get; private set; } = string.Empty;

    public bool IsRequired { get; private set; }
}
