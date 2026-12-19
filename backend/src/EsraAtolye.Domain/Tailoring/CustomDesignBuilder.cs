using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Tasarımı adım adım kurar ve eksik ya da tutarsız tasarımın teklif talebine dönüşmesini engeller
/// (Builder; FR-5.2, BR-07). Ölçü değerlerinin aralık ve oran kontrolü Builder'da değil, Measurement'taki
/// Strategy'dedir.
/// </summary>
public sealed class CustomDesignBuilder
{
    public const string TemplateIdKey = "templateId";
    public const string FabricIdKey = "fabricId";
    public const string OptionIdsKey = "optionIds";
    public const string MeasurementsKeyPrefix = "measurements.";

    private readonly Guid _userId;
    private readonly DateTimeOffset _createdAt;
    private readonly List<Guid> _optionIds = [];
    private readonly List<MeasurementEntry> _measurements = [];
    private GarmentTemplate? _template;
    private Guid _fabricId;

    public CustomDesignBuilder(Guid userId, DateTimeOffset createdAt)
    {
        _userId = Guard.AgainstNullOrEmpty(userId);
        _createdAt = createdAt;
    }

    public CustomDesignBuilder WithTemplate(GarmentTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        _template = template;
        return this;
    }

    public CustomDesignBuilder WithOption(Guid optionId)
    {
        _optionIds.Add(optionId);
        return this;
    }

    public CustomDesignBuilder WithFabric(Guid fabricId)
    {
        _fabricId = fabricId;
        return this;
    }

    public CustomDesignBuilder WithMeasurements(IEnumerable<MeasurementEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _measurements.AddRange(entries);
        return this;
    }

    /// <summary>Eksik ya da tutarsız tasarımı reddeder; bütün hatalar tek DesignValidationError'da toplanır.</summary>
    public Result<BuiltDesign> Build()
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        if (_template is null)
        {
            Add(errors, TemplateIdKey, "Model seçilmedi.");
        }

        if (_fabricId == Guid.Empty)
        {
            Add(errors, FabricIdKey, "Kumaş seçilmedi.");
        }

        var selected = new List<TemplateOption>();
        if (_template is not null)
        {
            CheckOptions(_template, selected, errors);
            CheckMeasurements(_template, selected, errors);
        }

        if (errors.Count > 0)
        {
            return Result.Failure<BuiltDesign>(
                new DesignValidationError(errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.Ordinal)));
        }

        var design = CustomDesign.Create(_userId, _template!.Id, _fabricId, selected.Select(o => o.Id), _createdAt);
        return Result.Success(new BuiltDesign(design, _measurements.ToArray()));
    }

    private void CheckOptions(GarmentTemplate template, List<TemplateOption> selected, Dictionary<string, List<string>> errors)
    {
        foreach (var optionId in _optionIds.Distinct())
        {
            var option = template.FindOption(optionId);
            if (option.IsFailure)
            {
                Add(errors, OptionIdsKey, option.Error.Message);
                continue;
            }

            selected.Add(option.Value);
        }

        if (selected.GroupBy(o => o.Group).Any(g => g.Count() > 1))
        {
            Add(errors, OptionIdsKey, "Aynı gruptan yalnızca bir seçenek seçilebilir.");
        }

        // BR-07: şablonun her grubunda bir seçim zorunlu.
        foreach (var group in template.AllowedOptionGroups)
        {
            var groupHasOptions = template.Options.Any(o => o.Group == group);
            if (groupHasOptions && selected.All(o => o.Group != group))
            {
                Add(errors, OptionIdsKey, $"{OptionGroupNames.Of(group)} seçilmedi.");
            }
        }
    }

    private void CheckMeasurements(GarmentTemplate template, List<TemplateOption> selected, Dictionary<string, List<string>> errors)
    {
        var given = _measurements.Select(m => m.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var (code, isRequired) in template.MeasurementRules)
        {
            if (isRequired && !given.Contains(code))
            {
                Add(errors, MeasurementsKeyPrefix + code, $"{MeasurementNames.Of(code)} zorunlu.");
            }
        }

        foreach (var rule in template.ConditionalMeasurementRules)
        {
            var isSelected = selected.Any(o => o.Group == rule.Group && o.Code == rule.OptionCode);
            if (isSelected && !given.Contains(rule.MeasurementCode))
            {
                Add(errors, MeasurementsKeyPrefix + rule.MeasurementCode, rule.Message);
            }
        }
    }

    private static void Add(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var messages))
        {
            messages = [];
            errors[key] = messages;
        }

        if (!messages.Contains(message))
        {
            messages.Add(message);
        }
    }
}
