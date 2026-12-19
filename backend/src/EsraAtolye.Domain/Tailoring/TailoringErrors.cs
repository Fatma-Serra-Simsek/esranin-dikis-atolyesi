using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

public static class TailoringErrors
{
    public static readonly Error UnknownTemplate =
        Error.Validation("Tailoring.UnknownTemplate", "Bilinmeyen model kodu.");

    public static readonly Error TemplateNotFound =
        Error.NotFound("Tailoring.TemplateNotFound", "Model bulunamadı.");

    public static readonly Error InvalidOptionCode =
        Error.Validation("Tailoring.InvalidOptionCode", "Seçenek kodu küçük harf ve kısa çizgiden oluşmalı.");

    public static readonly Error InvalidOptionName =
        Error.Validation("Tailoring.InvalidOptionName", "Seçenek adı boş olamaz.");

    public static readonly Error DuplicateOptionCode =
        Error.Validation("Tailoring.DuplicateOptionCode", "Bu seçenek kodu bu grupta zaten var.");

    public static readonly Error OptionNotFound =
        Error.Validation("Tailoring.OptionNotFound", "Seçilen seçenek bu modele ait değil.");

    public static Error OptionGroupNotAllowed(OptionGroup group) =>
        Error.Validation("Tailoring.OptionGroupNotAllowed", $"Bu modelde {OptionGroupNames.Of(group).ToLowerInvariant()} seçeneği yok.");
}
