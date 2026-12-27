using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public static class OrderingErrors
{
    public static readonly Error AddressNotFound =
        Error.NotFound("Ordering.AddressNotFound", "Adres bulunamadı.");

    public static readonly Error AddressLimitReached =
        Error.Conflict("Ordering.AddressLimitReached", "En fazla 10 adres kaydedebilirsiniz.");

    public static readonly Error OrderNotFound =
        Error.NotFound("Ordering.OrderNotFound", "Sipariş bulunamadı.");

    public static readonly Error InvalidStatusTransition =
        Error.Conflict("Ordering.InvalidStatusTransition", "Sipariş bu duruma geçirilemez.");

    public static readonly Error EmptyOrderItems =
        Error.Validation("Ordering.EmptyOrderItems", "Sipariş en az bir kalem içermelidir.");

    public static readonly Error CartEmpty =
        Error.Conflict("Ordering.CartEmpty", "Sepetiniz boş.");

    public static readonly Error CustomOrderUnavailable =
        Error.Conflict("Ordering.CustomOrderUnavailable", "Sepetteki özel dikim artık satın alınamaz; sepetinizden çıkarıldı.");

    public static readonly Error WaitingForCustomOrder =
        Error.Conflict("Ordering.WaitingForCustomOrder", "Hazır ürünler özel dikimle birlikte gönderilecek; önce özel dikimi kargoya verin.");

    public static readonly Error TrackingNoRequired =
        Error.Validation("Ordering.TrackingNoRequired", "Kargo takip numarası zorunlu.");

    public static readonly Error InvalidTrackingNo =
        Error.Validation("Ordering.InvalidTrackingNo", "Kargo takip numarası 3 ile 40 karakter arasında olmalı.");

    public static readonly Error InvalidShippingFee =
        Error.Validation("Ordering.InvalidShippingFee", "Kargo ücreti 0 ile 10.000 TL arasında olmalı.");

    public static readonly Error InvalidFreeShippingThreshold =
        Error.Validation("Ordering.InvalidFreeShippingThreshold", "Ücretsiz kargo eşiği 0'dan büyük ve en fazla 1.000.000 TL olmalı.");

    public static Error ProductUnavailable(string productName) =>
        Error.Conflict("Ordering.ProductUnavailable", $"'{productName}' şu anda satışta değil; sepetinizi güncelleyin.");

    public static Error InsufficientStock(string productName, string size) =>
        Error.Conflict("Ordering.InsufficientStock", $"'{productName}' ({size}) için stok yetersiz; sepetinizi güncelleyin.");
}
