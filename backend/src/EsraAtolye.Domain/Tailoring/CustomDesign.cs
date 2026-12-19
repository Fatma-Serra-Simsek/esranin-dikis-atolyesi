using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Müşterinin şablon, kumaş ve seçeneklerle oluşturduğu tasarım. CustomDesignBuilder ile kurulur.</summary>
public sealed class CustomDesign : AggregateRoot<Guid>
{
    private readonly List<CustomDesignSelection> _selections = [];

    private CustomDesign()
    {
    }

    private CustomDesign(Guid id, Guid userId, Guid templateId, Guid fabricId, DateTimeOffset createdAt) : base(id)
    {
        UserId = userId;
        TemplateId = templateId;
        FabricId = fabricId;
        CreatedAt = createdAt;
    }

    /// <summary>Identity.users.id bağı; veritabanında FK yoktur.</summary>
    public Guid UserId { get; private set; }

    public Guid TemplateId { get; private set; }

    /// <summary>Catalog.fabrics.id bağı; veritabanında FK yoktur.</summary>
    public Guid FabricId { get; private set; }

    /// <summary>Seçilen TemplateOption kimlikleri.</summary>
    public IReadOnlyCollection<CustomDesignSelection> Selections => _selections;

    public DateTimeOffset CreatedAt { get; private set; }

    internal static CustomDesign Create(
        Guid userId,
        Guid templateId,
        Guid fabricId,
        IEnumerable<Guid> optionIds,
        DateTimeOffset createdAt)
    {
        var design = new CustomDesign(Guid.NewGuid(), userId, templateId, fabricId, createdAt);
        design._selections.AddRange(optionIds.Select(optionId => new CustomDesignSelection(design.Id, optionId)));
        return design;
    }
}
