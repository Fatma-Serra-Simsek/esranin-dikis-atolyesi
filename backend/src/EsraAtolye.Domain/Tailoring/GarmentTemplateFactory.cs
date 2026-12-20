using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Koda göre doğru şablon alt sınıfını üretir (Factory Method).</summary>
public static class GarmentTemplateFactory
{
    private static readonly IReadOnlyDictionary<string, Func<Guid, string, GarmentTemplate>> Creators =
        new Dictionary<string, Func<Guid, string, GarmentTemplate>>(StringComparer.Ordinal)
        {
            [TemplateCodes.Skirt] = (id, name) => new SkirtTemplate(id, name),
            [TemplateCodes.Dress] = (id, name) => new DressTemplate(id, name),
            [TemplateCodes.Shirt] = (id, name) => new ShirtTemplate(id, name)
        };

    public static Result<GarmentTemplate> Create(string code, string name, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(code) || !Creators.TryGetValue(code, out var creator))
        {
            return Result.Failure<GarmentTemplate>(TailoringErrors.UnknownTemplate);
        }

        Guard.AgainstNullOrEmpty(name);
        var templateId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return Result.Success(creator(templateId, name.Trim()));
    }
}
