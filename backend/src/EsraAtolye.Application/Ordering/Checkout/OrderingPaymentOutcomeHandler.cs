using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Checkout;

public sealed class OrderingPaymentOutcomeHandler(
    IOrderRepository orderRepository,
    ICatalogStock catalogStock,
    ICartWriter cartWriter) : IPaymentOutcomeHandler
{
    public async Task<PaymentOutcomeResult> HandleAsync(
        Guid orderId,
        bool paymentSucceeded,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return new PaymentOutcomeResult(PaymentOutcomeKind.Failed, "order-not-found");
        }

        if (!paymentSucceeded)
        {
            // Başarısız ödemede sipariş PendingPayment, sepet olduğu gibi kalır.
            return new PaymentOutcomeResult(PaymentOutcomeKind.Failed, "payment-failed");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            order.RecordRefundedPayment(occurredAt);
            return new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, "cancelled-order-refunded");
        }

        if (order.Status != OrderStatus.PendingPayment)
        {
            return new PaymentOutcomeResult(PaymentOutcomeKind.Approved);
        }

        var stockItems = order.Items
            .Where(i => i.Kind == OrderItemKind.Product && i.ProductVariantId.HasValue)
            .Select(i => new StockDecreaseItem(i.ProductVariantId!.Value, i.Quantity))
            .ToArray();

        var stockDecreased = await catalogStock.TryDecreaseAsync(stockItems, cancellationToken);
        if (!stockDecreased)
        {
            order.RecordRefundedPayment(occurredAt);
            return new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, "out-of-stock-refunded");
        }

        order.MarkPaid(occurredAt);
        await cartWriter.ClearUserCartAsync(order.UserId, cancellationToken);

        return new PaymentOutcomeResult(PaymentOutcomeKind.Approved);
    }
}
