using EsraAtolye.Application.Tailoring.Templates;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Api.Tailoring;

public sealed record GarmentTemplateResponse(Guid Id, string Code, string Name)
{
    public static GarmentTemplateResponse FromDto(GarmentTemplateDto dto) => new(dto.Id, dto.Code, dto.Name);
}

public sealed record TemplateOptionResponse(Guid Id, string Code, string Name)
{
    public static TemplateOptionResponse FromDto(TemplateOptionDto dto) => new(dto.Id, dto.Code, dto.Name);
}

public sealed record TemplateOptionGroupResponse(string Group, IReadOnlyList<TemplateOptionResponse> Options)
{
    public static TemplateOptionGroupResponse FromDto(TemplateOptionGroupDto dto) =>
        new(OptionGroupContract.ToContract(dto.Group), dto.Options.Select(TemplateOptionResponse.FromDto).ToArray());
}

public sealed record TemplateMeasurementResponse(string MeasurementCode, bool IsRequired)
{
    public static TemplateMeasurementResponse FromDto(TemplateMeasurementDto dto) => new(dto.MeasurementCode, dto.IsRequired);
}

public sealed record TemplateOptionsResponse(
    GarmentTemplateResponse Template,
    IReadOnlyList<TemplateOptionGroupResponse> OptionGroups,
    IReadOnlyList<TemplateMeasurementResponse> Measurements)
{
    public static TemplateOptionsResponse FromDto(TemplateOptionsDto dto) =>
        new(
            GarmentTemplateResponse.FromDto(dto.Template),
            dto.OptionGroups.Select(TemplateOptionGroupResponse.FromDto).ToArray(),
            dto.Measurements.Select(TemplateMeasurementResponse.FromDto).ToArray());
}

/// <summary>OptionGroup enum'u sözleşmede küçük harfli yazılır (collar, sleeve, length, pocket, closure).</summary>
public static class OptionGroupContract
{
    public static string ToContract(OptionGroup group) => group.ToString().ToLowerInvariant();
}
