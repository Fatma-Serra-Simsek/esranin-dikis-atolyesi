using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public static class CatalogErrors
{
    public static readonly Error InvalidName =
        Error.Validation("Catalog.InvalidName", "Ad boş olamaz.");

    public static readonly Error InvalidPrice =
        Error.Validation("Catalog.InvalidPrice", "Fiyat negatif olamaz.");

    public static readonly Error NegativeStock =
        Error.Validation("Catalog.NegativeStock", "Stok negatif olamaz.");

    public static readonly Error DuplicateSize =
        Error.Validation("Catalog.DuplicateSize", "Bu beden üründe zaten var.");

    public static readonly Error InvalidSlug =
        Error.Validation("Catalog.InvalidSlug", "Slug yalnızca küçük harf, rakam ve tire içerebilir.");

    public static readonly Error InvalidSize =
        Error.Validation("Catalog.InvalidSize", "Beden boş olamaz.");

    public static readonly Error InvalidImageUrl =
        Error.Validation("Catalog.InvalidImageUrl", "Görsel adresi boş olamaz.");

    /// <summary>Kumaşın tür, renk ya da karışım alanı boşsa döner; mesaj alana göre değişir.</summary>
    public static Error MissingFabricDetail(string fieldDisplayName) =>
        Error.Validation("Catalog.MissingFabricDetail", $"{fieldDisplayName} boş olamaz.");

    public static readonly Error ProductNotFound =
        Error.NotFound("Catalog.ProductNotFound", "Ürün bulunamadı.");

    public static readonly Error FabricNotFound =
        Error.NotFound("Catalog.FabricNotFound", "Kumaş bulunamadı.");

    public static readonly Error ImageTooLarge =
        Error.Validation("Catalog.ImageTooLarge", "Görsel en fazla 5 MB olabilir.");

    public static readonly Error InvalidImage =
        Error.Validation("Catalog.InvalidImage", "Yalnızca JPEG, PNG ya da WebP görsel yüklenebilir.");

    public static readonly Error ImageResolutionTooHigh =
        Error.Validation("Catalog.ImageResolutionTooHigh", "Görselin çözünürlüğü çok yüksek; en fazla 40 megapiksel olabilir.");

    public static readonly Error SlugAlreadyExists =
        Error.Conflict("Catalog.SlugAlreadyExists", "Bu kısa ad başka bir üründe kullanılıyor.");

    public static readonly Error InsufficientStock =
        Error.Conflict("Catalog.InsufficientStock", "Ürün stoğu yetersiz.");
}
