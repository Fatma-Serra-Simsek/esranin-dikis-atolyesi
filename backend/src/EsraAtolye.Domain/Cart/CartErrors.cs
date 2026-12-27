using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Cart;

public static class CartErrors
{
    public static readonly Error VariantNotFound =
        Error.NotFound("Cart.VariantNotFound", "Ürün bedeni bulunamadı.");

    public static readonly Error ProductUnavailable =
        Error.Conflict("Cart.ProductUnavailable", "Bu ürün şu anda satışta değil.");

    public static readonly Error ItemNotFound =
        Error.NotFound("Cart.ItemNotFound", "Sepet kalemi bulunamadı.");

    public static readonly Error NotFound =
        Error.NotFound("Cart.NotFound", "Misafir sepeti bulunamadı.");

    public static readonly Error QuantityTooLow =
        Error.Validation("Cart.QuantityOutOfRange", "Adet en az 1 olmalıdır.");

    public static readonly Error QuantityTooHigh =
        Error.Validation("Cart.QuantityOutOfRange", "Bir üründen en fazla 10 adet ekleyebilirsiniz.");

    public static readonly Error CustomOrderNotApproved =
        Error.Conflict("Cart.CustomOrderNotApproved", "Yalnızca onaylanan özel sipariş sepete eklenebilir.");

    public static readonly Error CustomOrderAlreadyInCart =
        Error.Conflict("Cart.CustomOrderAlreadyInCart", "Bu özel sipariş zaten sepetinizde.");

    public static Error InsufficientStock(int availableStock) =>
        Error.Conflict("Cart.InsufficientStock", $"Bu bedenden en fazla {availableStock} adet alabilirsiniz.");
}
