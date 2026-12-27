using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Refunds;
using EsraAtolye.Application.Payments;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Checkout;

public sealed class OrderingPaymentOutcomeHandler(
    IOrderRepository orderRepository,
    ICatalogStock catalogStock,
    ICartWriter cartWriter,
    ICustomOrderPayment customOrderPayment) : IPaymentOutcomeHandler
{
    internal const string CustomOrderUnavailableRefundedReason = "cancelled-order-refunded";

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
            // Başarısız ödemede sipariş PendingPayment, sepet olduğu gibi kalır; özel sipariş Approved kalır.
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

        // Özel dikim kalemleri (g7-02): aynı kayıtta Paid yapılır ve siparişin teslimat adresi kopyalanır.
        // Özel sipariş bu arada Approved olmaktan çıktıysa yalnızca o kalem iade edilir; siparişin geri kalanı devam eder.
        var address = new PaidShippingAddress(
            order.ShippingAddress.FullName,
            order.ShippingAddress.Phone,
            order.ShippingAddress.City,
            order.ShippingAddress.District,
            order.ShippingAddress.AddressLine);
        var unavailableItemIds = new List<Guid>();
        foreach (var item in order.Items.Where(i => i.Kind == OrderItemKind.CustomOrder && i.CustomOrderId.HasValue))
        {
            var paid = await customOrderPayment.MarkPaidAsync(
                item.CustomOrderId!.Value,
                order.Id,
                order.UserId,
                address,
                occurredAt,
                cancellationToken);
            if (paid.IsFailure)
            {
                unavailableItemIds.Add(item.Id);
            }
        }

        if (unavailableItemIds.Count == order.Items.Count)
        {
            // Siparişte satın alınabilecek kalem kalmadı: ödemenin tamamı iade edilir.
            order.RecordRefundedPayment(occurredAt);
            return new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, CustomOrderUnavailableRefundedReason);
        }

        order.MarkPaid(occurredAt);
        await cartWriter.ClearUserCartAsync(order.UserId, cancellationToken);

        if (unavailableItemIds.Count == 0)
        {
            return new PaymentOutcomeResult(PaymentOutcomeKind.Approved);
        }

        var shippingRefs = ShipmentRefundPlanner.ShippingRefsToRefund(
            order,
            new HashSet<string>(StringComparer.Ordinal),
            unavailableItemIds);
        return new PaymentOutcomeResult(PaymentOutcomeKind.Approved, null, unavailableItemIds, shippingRefs);
    }
}
