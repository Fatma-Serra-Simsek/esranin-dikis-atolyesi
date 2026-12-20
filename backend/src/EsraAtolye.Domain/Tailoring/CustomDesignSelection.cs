namespace EsraAtolye.Domain.Tailoring;

/// <summary>Tasarımda seçilen şablon seçeneği (custom_design_selections); birincil anahtar (design_id, option_id).</summary>
public sealed class CustomDesignSelection
{
    private CustomDesignSelection()
    {
    }

    internal CustomDesignSelection(Guid designId, Guid optionId)
    {
        DesignId = designId;
        OptionId = optionId;
    }

    public Guid DesignId { get; private set; }

    public Guid OptionId { get; private set; }
}
