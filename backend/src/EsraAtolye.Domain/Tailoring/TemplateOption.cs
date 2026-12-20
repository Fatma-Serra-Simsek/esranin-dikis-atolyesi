using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Şablonun bir seçeneği (template_options).</summary>
public sealed class TemplateOption : Entity<Guid>
{
    private TemplateOption()
    {
    }

    internal TemplateOption(Guid id, Guid templateId, OptionGroup group, string code, string name) : base(id)
    {
        TemplateId = templateId;
        Group = group;
        Code = code;
        Name = name;
    }

    public Guid TemplateId { get; private set; }

    public OptionGroup Group { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;
}
