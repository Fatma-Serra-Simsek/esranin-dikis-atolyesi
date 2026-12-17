using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.Application.Payments;

internal sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IPaymentUrls paymentUrls,
    TimeProvider timeProvider) : IPaymentService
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
            return Result.Failure<PaymentStartResult>(PaymentsErrors.InitializationFailed);
        }

        paymentRepository.Add(payment);

        return Result.Success(new PaymentStartResult(
            request.OrderId,
            payment.Id,
            payment.Amount,
            init.CheckoutFormContent));
    }
}
