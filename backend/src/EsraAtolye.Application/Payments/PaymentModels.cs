using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.Application.Payments;

public sealed record PaymentBuyer(Guid UserId, string FullName, string Email, string ClientIp);

public sealed record PaymentAddressSnapshot(string ContactName, string City, string Address);

public sealed record PaymentBasketItem(
    string ItemRef,
    PaymentItemType ItemType,
    string Name,
    string Category,
    decimal Price);

public sealed record PaymentStartRequest(
    Guid OrderId,
    decimal Amount,
    PaymentBuyer Buyer,
    PaymentAddressSnapshot ShippingAddress,
    IReadOnlyList<PaymentBasketItem> Items);

public sealed record PaymentStartResult(
    Guid OrderId,
    Guid PaymentId,
    decimal Amount,
    string CheckoutFormContent);

public sealed record GatewayInitializeRequest(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string CallbackUrl,
    PaymentBuyer Buyer,
    PaymentAddressSnapshot ShippingAddress,
    IReadOnlyList<PaymentBasketItem> Items);

public sealed record GatewayInitializeResult(
    bool IsSuccess,
    string? Token,
    string? CheckoutFormContent,
    string? ErrorMessage);

public sealed record GatewayRetrieveItem(string ItemRef, string PaymentTransactionId, decimal PaidPrice);

public sealed record GatewayRetrieveResult(
    bool IsSuccess,
    string? ConversationId,
    string? ProviderPaymentId,
    string? PaymentStatus,
    decimal PaidPrice,
    bool SignatureValid,
    IReadOnlyList<GatewayRetrieveItem> Items,
    string? ErrorMessage);

public sealed record GatewayRefundItem(string PaymentTransactionId, decimal Amount);

public sealed record GatewayRefundRequest(
    string ProviderPaymentId,
    decimal Amount,
    DateTimeOffset PaymentCreatedAt,
    string? PaymentTransactionId,
    string ClientIp,
    IReadOnlyList<GatewayRefundItem>? Items = null);

/// <param name="RefundedTransactionIds">Başarısız sonuçta bile iade edilmiş kalemlerin işlem numaraları (kalem kalem iadede).</param>
public sealed record GatewayRefundResult(
    bool IsSuccess,
    string? ErrorMessage,
    IReadOnlyList<string>? RefundedTransactionIds = null);

public enum PaymentOutcomeKind
{
    Approved,
    RefundRequired,
    Failed
}

/// <param name="PartialRefundOrderItemIds">Onaylanan ödemede yalnızca bu kalemler iade edilir (ör. ödeme anında artık Approved olmayan özel sipariş; g7-02).</param>
/// <param name="PartialRefundShippingRefs">Kısmi iadeyle boşalan gönderimlerin kargo anahtarları.</param>
public sealed record PaymentOutcomeResult(
    PaymentOutcomeKind Kind,
    string? Reason = null,
    IReadOnlyList<Guid>? PartialRefundOrderItemIds = null,
    IReadOnlyList<string>? PartialRefundShippingRefs = null);

public sealed record PaymentCallbackRedirect(string RedirectUrl);

public interface IPaymentUrls
{
    string CallbackUrl { get; }

    string FrontendBaseUrl { get; }
}

public interface IPaymentGateway
{
    string ProviderName { get; }

    Task<GatewayInitializeResult> InitializeAsync(
        GatewayInitializeRequest request,
        CancellationToken cancellationToken = default);

    Task<GatewayRetrieveResult> RetrieveAsync(
        string token,
        CancellationToken cancellationToken = default);

    Task<GatewayRefundResult> RefundAsync(
        GatewayRefundRequest request,
        CancellationToken cancellationToken = default);
}

public interface IPaymentService
{
    Task<Result<PaymentStartResult>> StartAsync(
        PaymentStartRequest request,
        CancellationToken cancellationToken = default);
}

public interface IPaymentOutcomeHandler
{
    Task<PaymentOutcomeResult> HandleAsync(
        Guid orderId,
        bool paymentSucceeded,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Payment?> GetByProviderTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Siparişin başarılı (iade edilmiş kalemleri olabilir) ödemesi; yoksa null.</summary>
    Task<Payment?> GetPaidByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    void Add(Payment payment);
}
