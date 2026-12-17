using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Payments;
using FluentValidation;

namespace EsraAtolye.Application.Payments;

public sealed record HandlePaymentCallbackCommand(string Token, string ClientIp)
    : ICommand<Result<PaymentCallbackRedirect>>;

internal sealed class HandlePaymentCallbackCommandValidator : AbstractValidator<HandlePaymentCallbackCommand>
{
    public HandlePaymentCallbackCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Ödeme token bilgisi zorunludur.");
    }
}

internal sealed class HandlePaymentCallbackCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IPaymentOutcomeHandler outcomeHandler,
    IPaymentUrls paymentUrls,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IAppLogger<HandlePaymentCallbackCommandHandler> logger)
    : ICommandHandler<HandlePaymentCallbackCommand, Result<PaymentCallbackRedirect>>
{
    public async Task<Result<PaymentCallbackRedirect>> Handle(
        HandlePaymentCallbackCommand command,
        CancellationToken cancellationToken)
    {
        var retrieve = await paymentGateway.RetrieveAsync(command.Token, cancellationToken);

        if (!Guid.TryParse(retrieve.ConversationId, out var paymentId))
        {
            logger.LogWarning("Ödeme geri dönüşünde geçerli conversationId bulunamadı.");
            return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
        }

        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (payment is null)
        {
            logger.LogWarning("Ödeme kaydı bulunamadı. PaymentId: {PaymentId}", paymentId);
            return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
        }

        // Tekrarlanan geri dönüş: Pending değilse yeniden işlenmez.
        if (payment.Status != PaymentStatus.Pending)
        {
            return Result.Success(BuildRedirectForCompletedPayment(payment));
        }

        var paymentSucceeded = string.Equals(retrieve.PaymentStatus, "SUCCESS", StringComparison.OrdinalIgnoreCase);
        var roundedPaidPrice = decimal.Round(retrieve.PaidPrice, 2, MidpointRounding.AwayFromZero);

        if (!retrieve.IsSuccess
            || !retrieve.SignatureValid
            || (paymentSucceeded && roundedPaidPrice != payment.Amount))
        {
            logger.LogWarning("Ödeme doğrulaması başarısız oldu. PaymentId: {PaymentId}", payment.Id);
            return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
        }

        var transactionMap = retrieve.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.ItemRef) && !string.IsNullOrWhiteSpace(i.PaymentTransactionId))
            .GroupBy(i => i.ItemRef, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().PaymentTransactionId, StringComparer.Ordinal);

        const int maxAttempts = 2; // Çakışmada yalnızca 1 kez yeniden deneme (g5-06).
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var now = timeProvider.GetUtcNow();

            if (attempt > 1)
            {
                unitOfWork.ClearTracker();
                payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
                if (payment is null)
                {
                    return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
                }

                if (payment.Status != PaymentStatus.Pending)
                {
                    return Result.Success(BuildRedirectForCompletedPayment(payment));
                }
            }

            if (paymentSucceeded)
            {
                payment.MarkSucceeded(retrieve.ProviderPaymentId, transactionMap);
            }
            else
            {
                payment.MarkFailed(retrieve.ProviderPaymentId);
            }

            var outcome = await outcomeHandler.HandleAsync(payment.OrderId, paymentSucceeded, now, cancellationToken);

            if (outcome.Kind == PaymentOutcomeKind.RefundRequired)
            {
                var refundItems = payment.Items
                    .Where(i => !string.IsNullOrWhiteSpace(i.TransactionId))
                    .Select(i => new GatewayRefundItem(i.TransactionId!, i.Amount))
                    .ToArray();

                var refundResult = await paymentGateway.RefundAsync(
                    new GatewayRefundRequest(
                        retrieve.ProviderPaymentId ?? string.Empty,
                        payment.Amount,
                        payment.CreatedAt,
                        null,
                        command.ClientIp,
                        refundItems),
                    cancellationToken);

                if (refundResult.IsSuccess)
                {
                    payment.MarkRefunded(now);
                }
                else
                {
                    logger.LogError(null, "Ödeme iadesi başarısız oldu. PaymentId: {PaymentId}", payment.Id);
                }
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyException) when (attempt < maxAttempts)
            {
                logger.LogWarning(
                    "Ödeme geri dönüşünde eşzamanlılık çakışması; bir kez yeniden deneniyor. PaymentId: {PaymentId}",
                    payment.Id);
                continue;
            }

            return Result.Success(BuildRedirect(payment.OrderId, outcome));
        }

        return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
    }

    private PaymentCallbackRedirect BuildRedirectForCompletedPayment(Payment payment)
    {
        var baseUrl = paymentUrls.FrontendBaseUrl.TrimEnd('/');
        return payment.Status switch
        {
            PaymentStatus.Succeeded => new PaymentCallbackRedirect(
                $"{baseUrl}/odeme/sonuc?status=success&orderId={payment.OrderId}"),
            PaymentStatus.Refunded or PaymentStatus.PartiallyRefunded => new PaymentCallbackRedirect(
                $"{baseUrl}/odeme/sonuc?status=failed&orderId={payment.OrderId}&reason=order-refunded"),
            _ => new PaymentCallbackRedirect(
                $"{baseUrl}/odeme/sonuc?status=failed&orderId={payment.OrderId}&reason=payment-failed")
        };
    }

    private PaymentCallbackRedirect BuildRedirect(Guid orderId, PaymentOutcomeResult outcome)
    {
        var baseUrl = paymentUrls.FrontendBaseUrl.TrimEnd('/');
        if (outcome.Kind == PaymentOutcomeKind.Approved)
        {
            return new PaymentCallbackRedirect($"{baseUrl}/odeme/sonuc?status=success&orderId={orderId}");
        }

        var reason = Uri.EscapeDataString(string.IsNullOrWhiteSpace(outcome.Reason) ? "payment-failed" : outcome.Reason);
        return new PaymentCallbackRedirect($"{baseUrl}/odeme/sonuc?status=failed&orderId={orderId}&reason={reason}");
    }
}
