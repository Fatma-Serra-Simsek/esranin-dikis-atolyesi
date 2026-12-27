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

    public static readonly Error CustomOrderNotFound =
        Error.NotFound("Tailoring.CustomOrderNotFound", "Özel sipariş bulunamadı.");

    public static readonly Error InvalidStatusTransition =
        Error.Conflict("Tailoring.InvalidStatusTransition", "Özel sipariş bu durumda bu işleme izin vermiyor.");

    public static readonly Error QuoteExpired =
        Error.Conflict("Tailoring.QuoteExpired", "Teklifin süresi doldu; Esra'dan yeni teklif isteyin.");

    public static readonly Error QuoteNotExpired =
        Error.Conflict("Tailoring.QuoteNotExpired", "Teklifin geçerlilik süresi henüz dolmadı.");

    public static readonly Error InvalidTrackingNo =
        Error.Validation("Tailoring.InvalidTrackingNo", "Kargo takip numarası 3 ile 40 karakter arasında olmalı.");

    public static readonly Error TrackingNoRequired =
        Error.Validation("Tailoring.TrackingNoRequired", "Kargo takip numarası zorunlu.");

    public static readonly Error InvalidQuotePrice =
        Error.Validation("Tailoring.InvalidQuotePrice", "Teklif fiyatı sıfırdan büyük olmalı.");

    public static readonly Error InvalidDeliveryDays =
        Error.Validation("Tailoring.InvalidDeliveryDays", "Teslim süresi 1 ile 120 gün arasında olmalı.");

    public static readonly Error QuoteNoteTooLong =
        Error.Validation("Tailoring.QuoteNoteTooLong", "Not en fazla 1000 karakter olabilir.");

    public static Error OptionGroupNotAllowed(OptionGroup group) =>
        Error.Validation("Tailoring.OptionGroupNotAllowed", $"Bu modelde {OptionGroupNames.Of(group).ToLowerInvariant()} seçeneği yok.");
}
