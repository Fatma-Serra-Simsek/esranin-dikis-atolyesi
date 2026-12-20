namespace EsraAtolye.Domain.Tailoring;

/// <summary>Şablon kodları (sözleşmedeki TemplateCode); garment_templates.code sütununun değerleri.</summary>
public static class TemplateCodes
{
    public const string Skirt = "SKIRT";
    public const string Dress = "DRESS";
    public const string Shirt = "SHIRT";

    public static readonly IReadOnlyList<string> All = [Skirt, Dress, Shirt];
}
