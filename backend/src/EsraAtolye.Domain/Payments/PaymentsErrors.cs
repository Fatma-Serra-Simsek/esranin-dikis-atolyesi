using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Payments;

public static class PaymentsErrors
{
    public static readonly Error InitializationFailed =
        Error.Conflict("Payments.InitializationFailed", "Ödeme başlatılamadı. Lütfen tekrar deneyin.");

    public static readonly Error InvalidCallback =
        Error.Validation("Payments.InvalidCallback", "Ödeme geri dönüşü doğrulanamadı.");

    public static readonly Error RefundFailed =
        Error.Conflict("Payments.RefundFailed", "İade yapılamadı; biraz sonra tekrar deneyin.");

    public static readonly Error InvalidStatusTransition =
        Error.Conflict("Payments.InvalidStatusTransition", "Ödeme bu duruma geçirilemez.");
}
