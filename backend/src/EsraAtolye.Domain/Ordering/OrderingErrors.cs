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

    public static readonly Error CustomOrderNotSupported =
        Error.Conflict("Ordering.CustomOrderNotSupported", "Özel dikim satırının ödeme işlemi henüz aktif değil.");

    public static Error ProductUnavailable(string productName) =>
        Error.Conflict("Ordering.ProductUnavailable", $"'{productName}' şu anda satışta değil; sepetinizi güncelleyin.");

    public static Error InsufficientStock(string productName, string size) =>
        Error.Conflict("Ordering.InsufficientStock", $"'{productName}' ({size}) için stok yetersiz; sepetinizi güncelleyin.");
}
