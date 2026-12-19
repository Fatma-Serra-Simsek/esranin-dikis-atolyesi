using System.Text.RegularExpressions;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Kıyafet şablonu (Factory Method). Her alt sınıf hangi seçenek gruplarına ve ölçülere izin verildiğini söyler;
/// yeni bir model mevcut kodu değiştirmeden yeni bir alt sınıfla eklenir. EF'te tek tablo kalıtımı (TPH),
/// ayırıcı sütun <c>code</c>.
/// </summary>
public abstract partial class GarmentTemplate : AggregateRoot<Guid>
{
    private readonly List<TemplateOption> _options = [];
    private readonly List<TemplateMeasurement> _measurements = [];

    protected GarmentTemplate()
    {
    }

    protected GarmentTemplate(Guid id, string code, string name) : base(id)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public IReadOnlyCollection<TemplateOption> Options => _options;

    public IReadOnlyCollection<TemplateMeasurement> Measurements => _measurements;

    /// <summary>Bu modelde izin verilen seçenek grupları (sabit sırayla).</summary>
    public abstract IReadOnlyList<OptionGroup> AllowedOptionGroups { get; }

    /// <summary>Ölçü kodu → zorunlu mu. Koşullu zorunlu ölçüler burada isteğe bağlı görünür.</summary>
    public abstract IReadOnlyDictionary<string, bool> MeasurementRules { get; }

    /// <summary>Seçeneğe bağlı zorunlu ölçüler (G6 ortak kararları); CustomDesignBuilder uygular.</summary>
    public virtual IReadOnlyList<ConditionalMeasurementRule> ConditionalMeasurementRules => [];

    public Result<TemplateOption> AddOption(OptionGroup group, string code, string name, Guid? id = null)
    {
        if (!AllowedOptionGroups.Contains(group))
        {
            return Result.Failure<TemplateOption>(TailoringErrors.OptionGroupNotAllowed(group));
        }

        if (string.IsNullOrWhiteSpace(code) || !OptionCodePattern().IsMatch(code))
        {
            return Result.Failure<TemplateOption>(TailoringErrors.InvalidOptionCode);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<TemplateOption>(TailoringErrors.InvalidOptionName);
        }

        if (_options.Any(o => o.Group == group && o.Code == code))
        {
            return Result.Failure<TemplateOption>(TailoringErrors.DuplicateOptionCode);
        }

        var optionId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        var option = new TemplateOption(optionId, Id, group, code, name.Trim());
        _options.Add(option);
        return Result.Success(option);
    }

    /// <summary>
    /// MeasurementRules'tan Measurements listesini kurar. Yalnızca eksik ölçüleri ekler, var olanı değiştirmez;
    /// seed ve testler kullanır.
    /// </summary>
    public void SyncMeasurements()
    {
        foreach (var (code, isRequired) in MeasurementRules)
        {
            if (_measurements.All(m => m.MeasurementCode != code))
            {
                _measurements.Add(new TemplateMeasurement(Id, code, isRequired));
            }
        }
    }

    public Result<TemplateOption> FindOption(Guid optionId)
    {
        var option = _options.FirstOrDefault(o => o.Id == optionId);
        return option is null
            ? Result.Failure<TemplateOption>(TailoringErrors.OptionNotFound)
            : Result.Success(option);
    }

    [GeneratedRegex("^[a-z]+(-[a-z]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex OptionCodePattern();
}
