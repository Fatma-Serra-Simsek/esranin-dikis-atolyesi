using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Refunds;

/// <summary>
/// Tailoring'in ödenmiş özel siparişi iptal ederken o siparişin bağlı olduğu sipariş kalemini (ve boşalan gönderimin
/// kargosunu) iade ettirmesi için arayüz (g7-03). Tailoring, Payments'a doğrudan gitmez.
/// </summary>
public interface IOrderItemRefund
{
    /// <returns>İade edilen tutar; özel sipariş ödenmiş bir siparişe bağlı değilse 0.</returns>
    Task<Result<decimal>> RefundCustomOrderAsync(Guid customOrderId, CancellationToken cancellationToken = default);
}

/// <summary>Bir gönderimin bütün kalemleri iade edilince o gönderimin kargo kalemi de iade edilir (G7 ortak kararları).</summary>
internal static class ShipmentRefundPlanner
{
    public static IReadOnlyList<string> ShippingRefsToRefund(
        Order order,
        IReadOnlySet<string> alreadyRefundedRefs,
        IReadOnlyCollection<Guid> itemIdsBeingRefunded)
    {
        var inactive = alreadyRefundedRefs
            .Concat(itemIdsBeingRefunded.Select(id => id.ToString()))
            .ToHashSet(StringComparer.Ordinal);

        return order.Items
            .GroupBy(i => order.ShipmentRefFor(i.Kind))
            .Where(g => g.All(i => inactive.Contains(i.Id.ToString())))
            .Select(g => g.Key)
            .Where(shipmentRef => !alreadyRefundedRefs.Contains(shipmentRef))
            .ToArray();
    }
}

internal sealed class OrderItemRefund(
    IOrderRepository orderRepository,
    IPaymentRefundService refundService,
    IAppLogger<OrderItemRefund> logger) : IOrderItemRefund
{
    public async Task<Result<decimal>> RefundCustomOrderAsync(Guid customOrderId, CancellationToken cancellationToken = default)
    {
        var candidates = await orderRepository.ListPaidByCustomOrderIdAsync(customOrderId, cancellationToken);
        foreach (var order in candidates)
        {
            var item = order.Items.First(i => i.CustomOrderId == customOrderId);
            var refunded = await refundService.GetRefundedItemRefsAsync(order.Id, cancellationToken);
            if (refunded.Contains(item.Id.ToString()))
            {
                // Bu siparişte kalem ödeme anında iade edilmiş (özel sipariş başka siparişle ödenmiş); diğer siparişe bakılır.
                continue;
            }

            var shippingRefs = ShipmentRefundPlanner.ShippingRefsToRefund(order, refunded, [item.Id]);
            return await refundService.RefundItemsAsync(order.Id, [item.Id], shippingRefs, cancellationToken);
        }

        logger.LogWarning("İptal edilen özel sipariş ödenmiş bir siparişe bağlı değil; iade yapılmadı. CustomOrderId: {CustomOrderId}", customOrderId);
        return Result.Success(0m);
    }
}
