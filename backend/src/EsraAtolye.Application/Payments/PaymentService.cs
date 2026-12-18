using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.Application.Payments;

internal sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IPaymentUrls paymentUrls,
    TimeProvider timeProvider,
    IAppLogger<PaymentService> logger) : IPaymentService
{
    public async Task<Result<PaymentStartResult>> StartAsync(
        PaymentStartRequest request,
        CancellationToken cancellationToken = default)
    {
        var drafts = request.Items
            .Select(i => new PaymentItemDraft(i.ItemType, i.ItemRef, i.Price))
            .ToArray();

        var payment = Payment.CreatePending(
            request.OrderId,
            paymentGateway.ProviderName,
            request.Amount,
            drafts,
            timeProvider.GetUtcNow());

        var init = await paymentGateway.InitializeAsync(
            new GatewayInitializeRequest(
                payment.Id,
                request.OrderId,
                payment.Amount,
                paymentUrls.CallbackUrl,
                request.Buyer,
                request.ShippingAddress,
                request.Items),
            cancellationToken);

        if (!init.IsSuccess || string.IsNullOrWhiteSpace(init.CheckoutFormContent))
        {
            // Sağlayıcının hata metni kişisel veri içermez; anahtar ve alıcı bilgisi loglanmaz.
            logger.LogWarning(
                "Ödeme başlatılamadı. PaymentId: {PaymentId}, Sağlayıcı: {Provider}, Sağlayıcı mesajı: {ProviderError}",
                payment.Id,
                paymentGateway.ProviderName,
                init.ErrorMessage ?? "(boş)");
            return Result.Failure<PaymentStartResult>(PaymentsErrors.InitializationFailed);
        }

        payment.SetProviderToken(init.Token);
        paymentRepository.Add(payment);

        return Result.Success(new PaymentStartResult(
            request.OrderId,
            payment.Id,
            payment.Amount,
            init.CheckoutFormContent));
    }
}
