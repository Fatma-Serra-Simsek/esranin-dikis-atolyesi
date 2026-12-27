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
    IPaymentRefundService refundService,
    IPaymentUrls paymentUrls,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IAppLogger<HandlePaymentCallbackCommandHandler> logger)
    : ICommandHandler<HandlePaymentCallbackCommand, Result<PaymentCallbackRedirect>>
{
    internal const string PaymentFailedReason = "payment-failed";
    internal const string OutOfStockRefundedReason = "out-of-stock-refunded";
    internal const string RefundPendingReason = "refund-pending";

    public async Task<Result<PaymentCallbackRedirect>> Handle(
        HandlePaymentCallbackCommand command,
        CancellationToken cancellationToken)
    {
        var retrieve = await paymentGateway.RetrieveAsync(command.Token, cancellationToken);

        // iyzico başarısız ödemede conversationId göndermeyebilir; o zaman ödeme formun token'ıyla bulunur.
        var payment = Guid.TryParse(retrieve.ConversationId, out var conversationPaymentId)
            ? await paymentRepository.GetByIdAsync(conversationPaymentId, cancellationToken)
            : await paymentRepository.GetByProviderTokenAsync(command.Token, cancellationToken);
        if (payment is null)
        {
            logger.LogWarning("Ödeme geri dönüşü için ödeme kaydı bulunamadı.");
            return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
        }

        var paymentId = payment.Id;

        // Tekrarlanan geri dönüş: Pending değilse yeniden işlenmez.
        if (payment.Status != PaymentStatus.Pending)
        {
            return Result.Success(BuildRedirectForCompletedPayment(payment));
        }

        // Sağlayıcı ödemeyi başarısız döndürdüyse (status=failure ya da paymentStatus=FAILURE) imza beklenmez;
        // ödeme Failed olur ve müşteri başarısız sonuç sayfasına gider. Başarılı ödeme imza ve tutarla doğrulanır.
        var paymentSucceeded = retrieve.IsSuccess
            && string.Equals(retrieve.PaymentStatus, "SUCCESS", StringComparison.OrdinalIgnoreCase);
        var roundedPaidPrice = decimal.Round(retrieve.PaidPrice, 2, MidpointRounding.AwayFromZero);

        if (!paymentSucceeded)
        {
            logger.LogWarning(
                "Sağlayıcı ödemeyi başarısız döndürdü. PaymentId: {PaymentId}, Sağlayıcı mesajı: {ProviderError}",
                payment.Id,
                retrieve.ErrorMessage ?? retrieve.PaymentStatus ?? "(boş)");
        }

        if (paymentSucceeded && (!retrieve.SignatureValid || roundedPaidPrice != payment.Amount))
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
            if (outcome.Kind != PaymentOutcomeKind.Approved)
            {
                payment.RecordOutcomeReason(string.IsNullOrWhiteSpace(outcome.Reason) ? PaymentFailedReason : outcome.Reason);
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

            // İade, sonuç kaydedildikten sonra ve yalnızca bir kez istenir; yeniden deneme döngüsü iadeyi tekrarlamaz.
            if (outcome.Kind == PaymentOutcomeKind.RefundRequired)
            {
                await RefundAsync(payment, retrieve.ProviderPaymentId, command.ClientIp, cancellationToken);
                return Result.Success(BuildRedirectForCompletedPayment(payment));
            }

            // Ödeme onaylandı ama bazı kalemler satın alınamıyor (ör. özel sipariş artık Approved değil): yalnızca onlar iade edilir.
            if (outcome.Kind == PaymentOutcomeKind.Approved
                && (outcome.PartialRefundOrderItemIds is { Count: > 0 } || outcome.PartialRefundShippingRefs is { Count: > 0 }))
            {
                var partial = await refundService.RefundItemsAsync(
                    payment.OrderId,
                    outcome.PartialRefundOrderItemIds ?? [],
                    outcome.PartialRefundShippingRefs ?? [],
                    cancellationToken);
                if (partial.IsFailure)
                {
                    logger.LogError(
                        null,
                        "Ödemede satın alınamayan kalemin iadesi yapılamadı; elle iade gerekiyor. OrderId: {OrderId}",
                        payment.OrderId);
                }
            }

            return Result.Success(BuildRedirect(payment.OrderId, outcome));
        }

        return Result.Failure<PaymentCallbackRedirect>(PaymentsErrors.InvalidCallback);
    }

    private async Task RefundAsync(
        Payment payment,
        string? providerPaymentId,
        string clientIp,
        CancellationToken cancellationToken)
    {
        var refundItems = payment.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.TransactionId))
            .Select(i => new GatewayRefundItem(i.TransactionId!, i.Amount))
            .ToArray();

        GatewayRefundResult refundResult;
        try
        {
            refundResult = await paymentGateway.RefundAsync(
                new GatewayRefundRequest(
                    providerPaymentId ?? string.Empty,
                    payment.Amount,
                    payment.CreatedAt,
                    null,
                    clientIp,
                    refundItems),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Ödeme iadesi sırasında hata oluştu. PaymentId: {PaymentId}", payment.Id);
            refundResult = new GatewayRefundResult(false, null);
        }

        if (refundResult.IsSuccess)
        {
            payment.MarkRefunded(timeProvider.GetUtcNow());
        }
        else
        {
            var now = timeProvider.GetUtcNow();
            foreach (var transactionId in refundResult.RefundedTransactionIds ?? [])
            {
                payment.MarkItemRefunded(transactionId, now);
            }

            payment.MarkRefundFailed();
            payment.RecordOutcomeReason(RefundPendingReason);
            logger.LogError(
                null,
                "Ödeme iadesi başarısız oldu; elle iade gerekiyor. PaymentId: {PaymentId}, OrderId: {OrderId}",
                payment.Id,
                payment.OrderId);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private PaymentCallbackRedirect BuildRedirectForCompletedPayment(Payment payment)
    {
        var baseUrl = paymentUrls.FrontendBaseUrl.TrimEnd('/');
        if (payment.Status == PaymentStatus.Succeeded && payment.OutcomeReason is null)
        {
            return new PaymentCallbackRedirect($"{baseUrl}/odeme/sonuc?status=success&orderId={payment.OrderId}");
        }

        // İlk geri dönüşte kaydedilen sebep korunur (g5-12'deki sebep listesi).
        // Succeeded ama sebebi kayıtlı: iade istenmiş fakat sonucu kaydedilememiş; para dönmüş sayılmaz.
        var reason = payment.Status switch
        {
            PaymentStatus.Succeeded or PaymentStatus.RefundFailed => RefundPendingReason,
            PaymentStatus.Failed => payment.OutcomeReason ?? PaymentFailedReason,
            _ => payment.OutcomeReason ?? OutOfStockRefundedReason
        };

        return new PaymentCallbackRedirect(
            $"{baseUrl}/odeme/sonuc?status=failed&orderId={payment.OrderId}&reason={Uri.EscapeDataString(reason)}");
    }

    private PaymentCallbackRedirect BuildRedirect(Guid orderId, PaymentOutcomeResult outcome)
    {
        var baseUrl = paymentUrls.FrontendBaseUrl.TrimEnd('/');
        if (outcome.Kind == PaymentOutcomeKind.Approved)
        {
            return new PaymentCallbackRedirect($"{baseUrl}/odeme/sonuc?status=success&orderId={orderId}");
        }

        var reason = Uri.EscapeDataString(string.IsNullOrWhiteSpace(outcome.Reason) ? PaymentFailedReason : outcome.Reason);
        return new PaymentCallbackRedirect($"{baseUrl}/odeme/sonuc?status=failed&orderId={orderId}&reason={reason}");
    }
}
