using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Tailoring.Templates;

public sealed record GarmentTemplateDto(Guid Id, string Code, string Name);

public sealed record TemplateOptionDto(Guid Id, string Code, string Name);

public sealed record TemplateOptionGroupDto(OptionGroup Group, IReadOnlyList<TemplateOptionDto> Options);

public sealed record TemplateMeasurementDto(string MeasurementCode, bool IsRequired);

public sealed record TemplateOptionsDto(
    GarmentTemplateDto Template,
    IReadOnlyList<TemplateOptionGroupDto> OptionGroups,
    IReadOnlyList<TemplateMeasurementDto> Measurements);

/// <summary>Şablon okuma sorguları; uygulaması bellek içi önbellek kullanır (NFR-08; veri yalnızca seed ile değişir).</summary>
public interface ITemplateQueries
{
    Task<IReadOnlyList<GarmentTemplateDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<TemplateOptionsDto?> GetOptionsAsync(Guid templateId, CancellationToken cancellationToken = default);
}

/// <summary>Şablon listesi ve seçenek yanıtı için ortak sıralama kuralları.</summary>
public static class TemplateOrdering
{
    /// <summary>Şablonlar kod sırasıyla değil SKIRT, DRESS, SHIRT sırasıyla listelenir.</summary>
    public static int IndexOf(string code)
    {
        var index = TemplateCodes.All.ToList().IndexOf(code);
        return index < 0 ? int.MaxValue : index;
    }

    public static TemplateOptionsDto ToOptionsDto(GarmentTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        // Gruplar sabit sırayla (collar, sleeve, length, pocket, closure); şablonda olmayan grup listelenmez.
        // Seçenekler seed sırasıyla: seed kimlikleri sırayla arttığı için kimliğe göre sıralanır.
        var groups = template.AllowedOptionGroups
            .Select(group => new TemplateOptionGroupDto(
                group,
                template.Options
                    .Where(o => o.Group == group)
                    .OrderBy(o => o.Id.ToString("N"), StringComparer.Ordinal)
                    .Select(o => new TemplateOptionDto(o.Id, o.Code, o.Name))
                    .ToArray()))
            .Where(g => g.Options.Count > 0)
            .ToArray();

        var measurements = template.Measurements
            .OrderBy(m => MeasurementCodes.All.ToList().IndexOf(m.MeasurementCode))
            .Select(m => new TemplateMeasurementDto(m.MeasurementCode, m.IsRequired))
            .ToArray();

        return new TemplateOptionsDto(
            new GarmentTemplateDto(template.Id, template.Code, template.Name),
            groups,
            measurements);
    }
}
