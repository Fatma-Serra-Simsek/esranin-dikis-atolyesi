using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.Application.Payments;

/// <summary>
/// Kalem bazlı kısmi iade (g7-02). Sipariş kalemleri ve kargo kalemleri payment_items'taki işlem numaralarıyla
/// sağlayıcıda tek tek iade edilir; iade edilen kaleme refunded_at yazılır, ödeme PartiallyRefunded ya da (hepsi
/// iade edildiyse) Refunded olur. Önce iade, sonra iptal: çağıran taraf yalnızca başarılı sonuçta siparişi değiştirir.
/// </summary>
public interface IPaymentRefundService
{
    /// <param name="orderItemIds">İade edilecek sipariş kalemleri (payment_items.item_ref = order_items.id).</param>
    /// <param name="shippingRefs">İade edilecek kargo kalemleri (ör. shipping-0); ödemede olmayan anahtar atlanır.</param>
    Task<Result<decimal>> RefundItemsAsync(
        Guid orderId,
        IReadOnlyCollection<Guid> orderItemIds,
        IReadOnlyCollection<string> shippingRefs,
        CancellationToken cancellationToken = default);

    /// <summary>Siparişin ödemesinde iade edilmiş sipariş kalemleri (item_ref) ve kargo anahtarları.</summary>
    Task<IReadOnlySet<string>> GetRefundedItemRefsAsync(Guid orderId, CancellationToken cancellationToken = default);
}

internal sealed class PaymentRefundService(
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IAppLogger<PaymentRefundService> logger) : IPaymentRefundService
{
    private const string RefundClientIp = "127.0.0.1";

    public async Task<Result<decimal>> RefundItemsAsync(
        Guid orderId,
        IReadOnlyCollection<Guid> orderItemIds,
        IReadOnlyCollection<string> shippingRefs,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetPaidByOrderIdAsync(orderId, cancellationToken);
        if (payment is null)
        {
            logger.LogWarning("İade için ödenmiş ödeme kaydı bulunamadı. OrderId: {OrderId}", orderId);
            return Result.Failure<decimal>(PaymentsErrors.RefundFailed);
        }

        var refs = orderItemIds.Select(id => id.ToString())
            .Concat(shippingRefs)
            .ToHashSet(StringComparer.Ordinal);

        var items = payment.Items
            .Where(i => refs.Contains(i.ItemRef) && !i.RefundedAt.HasValue && i.Amount > 0m)
            .ToArray();

        // Tutarı olan bir sipariş kalemi ödemede yoksa ya da işlem numarası yoksa iade yapılamaz.
        var missingOrderItem = orderItemIds
            .Select(id => id.ToString())
            .Any(r => payment.Items.All(i => i.ItemRef != r));
        if (missingOrderItem || items.Any(i => string.IsNullOrWhiteSpace(i.TransactionId)))
        {
            logger.LogError(null, "İade edilecek kalemin işlem numarası bulunamadı. PaymentId: {PaymentId}", payment.Id);
            return Result.Failure<decimal>(PaymentsErrors.RefundFailed);
        }

        decimal refunded = 0m;
        var failed = false;
        foreach (var item in items)
        {
            GatewayRefundResult result;
            try
            {
                result = await paymentGateway.RefundAsync(
                    new GatewayRefundRequest(
                        payment.ProviderPaymentId ?? string.Empty,
                        item.Amount,
                        payment.CreatedAt,
                        item.TransactionId,
                        RefundClientIp),
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Kalem iadesi sırasında hata oluştu. PaymentId: {PaymentId}", payment.Id);
                result = new GatewayRefundResult(false, null);
            }

            if (!result.IsSuccess)
            {
                failed = true;
                break;
            }

            payment.MarkItemRefunded(item.TransactionId!, timeProvider.GetUtcNow());
            refunded += item.Amount;
        }

        // İade edilen kalemler (başarısızlıktan öncekiler de) kaydedilir; para müşteriye dönmüştür.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (failed)
        {
            logger.LogError(null, "Kalem iadesi başarısız oldu. PaymentId: {PaymentId}, OrderId: {OrderId}", payment.Id, orderId);
            return Result.Failure<decimal>(PaymentsErrors.RefundFailed);
        }

        return Result.Success(decimal.Round(refunded, 2, MidpointRounding.AwayFromZero));
    }

    public async Task<IReadOnlySet<string>> GetRefundedItemRefsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetPaidByOrderIdAsync(orderId, cancellationToken);
        return payment is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : payment.Items.Where(i => i.RefundedAt.HasValue).Select(i => i.ItemRef).ToHashSet(StringComparer.Ordinal);
    }
}
