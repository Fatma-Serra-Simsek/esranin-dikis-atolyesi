using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Application.Payments;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.Application.Ordering.Checkout;

public sealed class CheckoutFacade(
    ICartReader cartReader,
    ICartWriter cartWriter,
    IProductVariantLookup variantLookup,
    ICustomOrderCartInfo customOrderCartInfo,
    IAddressRepository addressRepository,
    IOrderRepository orderRepository,
    IOrderNumberGenerator orderNumberGenerator,
    IShippingFeeCalculator shippingFeeCalculator,
    IUserContactLookup userContactLookup,
    IPaymentService paymentService,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result<PaymentStartResult>> CheckoutAsync(
        Guid userId,
        Guid addressId,
        ShippingMode? shippingMode,
        string clientIp,
        CancellationToken cancellationToken = default)
    {
        var cartLines = await cartReader.GetUserCartLinesAsync(userId, cancellationToken);
        if (cartLines.Count == 0)
        {
            return Result.Failure<PaymentStartResult>(OrderingErrors.CartEmpty);
        }

        // Özel dikim satırları (g7-02): kullanıcının ve Approved olmalı; değilse 409 ve satır sepetten düşer.
        var customOrderIds = cartLines
            .Where(l => l.Kind == CartItemKind.CustomOrder && l.CustomOrderId.HasValue)
            .Select(l => l.CustomOrderId!.Value)
            .Distinct()
            .ToArray();
        var customOrders = await customOrderCartInfo.GetAsync(customOrderIds, cancellationToken);
        var unavailableCustomOrders = customOrderIds
            .Where(id => !customOrders.TryGetValue(id, out var info) || !info.IsPurchasableBy(userId))
            .ToArray();
        if (unavailableCustomOrders.Length > 0)
        {
            await cartWriter.RemoveCustomOrderItemsAsync(userId, unavailableCustomOrders, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<PaymentStartResult>(OrderingErrors.CustomOrderUnavailable);
        }

        var variantIds = cartLines
            .Where(l => l.ProductVariantId.HasValue)
            .Select(l => l.ProductVariantId!.Value)
            .Distinct()
            .ToArray();

        var variants = await variantLookup.GetByIdsAsync(variantIds, cancellationToken);

        var orderDrafts = new List<OrderItemDraft>();
        var pricingLines = new List<OrderLinePricing>();

        foreach (var line in cartLines)
        {
            if (line.Kind == CartItemKind.CustomOrder)
            {
                // Stok düşülmez; ProductVariantId ve Size boştur. Ad ve fiyat son teklifin sepetteki haliyle kopyalanır.
                var info = customOrders[line.CustomOrderId!.Value];
                var customPrice = OrderTotals.Round(info.LatestQuotePrice!.Value);
                orderDrafts.Add(new OrderItemDraft(
                    OrderItemKind.CustomOrder,
                    null,
                    info.Id,
                    info.DisplayName,
                    null,
                    customPrice,
                    1));
                pricingLines.Add(new OrderLinePricing(customPrice, 1, true));
                continue;
            }

            if (!line.ProductVariantId.HasValue
                || !variants.TryGetValue(line.ProductVariantId.Value, out var variant))
            {
                return Result.Failure<PaymentStartResult>(OrderingErrors.ProductUnavailable("Sepetteki ürün"));
            }

            if (!variant.IsAvailable)
            {
                return Result.Failure<PaymentStartResult>(OrderingErrors.ProductUnavailable(variant.ProductName));
            }

            if (line.Quantity > variant.StockQuantity)
            {
                return Result.Failure<PaymentStartResult>(
                    OrderingErrors.InsufficientStock(variant.ProductName, variant.Size));
            }

            var unitPrice = OrderTotals.Round(variant.UnitPrice);
            orderDrafts.Add(new OrderItemDraft(
                OrderItemKind.Product,
                variant.VariantId,
                null,
                variant.ProductName,
                variant.Size,
                unitPrice,
                line.Quantity));
            pricingLines.Add(new OrderLinePricing(unitPrice, line.Quantity, false));
        }

        var address = await addressRepository.GetByIdForUserAsync(addressId, userId, cancellationToken);
        if (address is null)
        {
            return Result.Failure<PaymentStartResult>(OrderingErrors.AddressNotFound);
        }

        var effectiveMode = shippingMode ?? ShippingMode.Together;
        var totals = shippingFeeCalculator.CalculateForLines(pricingLines, effectiveMode);

        // Sözleşme kuralı 2: önceki PendingPayment siparişleri Cancelled olur.
        var previousPendingOrders = await orderRepository.ListPendingByUserIdAsync(userId, cancellationToken);
        foreach (var previous in previousPendingOrders)
        {
            previous.Cancel();
        }

        var now = timeProvider.GetUtcNow();
        var orderNo = await orderNumberGenerator.NextAsync(cancellationToken);
        var shippingSnapshot = ShippingAddress.FromAddress(address);

        var orderResult = Order.Create(
            orderNo,
            userId,
            effectiveMode,
            totals.ShippingFee,
            shippingSnapshot,
            orderDrafts,
            now);

        if (orderResult.IsFailure)
        {
            return Result.Failure<PaymentStartResult>(orderResult.Error);
        }

        var order = orderResult.Value;
        orderRepository.Add(order);

        var buyer = await userContactLookup.GetByIdAsync(userId, cancellationToken);
        var buyerInfo = new PaymentBuyer(
            userId,
            buyer?.FullName ?? shippingSnapshot.FullName,
            buyer?.Email ?? string.Empty,
            string.IsNullOrWhiteSpace(clientIp) ? "127.0.0.1" : clientIp);

        var basketItems = new List<PaymentBasketItem>();
        foreach (var item in order.Items)
        {
            basketItems.Add(new PaymentBasketItem(
                item.Id.ToString(),
                PaymentItemType.OrderItem,
                item.ProductName,
                item.Kind == OrderItemKind.CustomOrder ? "Özel Dikim" : "Hazır Ürün",
                item.LineTotal));
        }

        var shipments = order.GetShipments();
        for (var i = 0; i < shipments.Count; i++)
        {
            var (label, shipmentSubtotal) = shipments[i];
            var shipmentFee = shippingFeeCalculator.CalculateForShipment(shipmentSubtotal);
            if (shipmentFee > 0m)
            {
                basketItems.Add(new PaymentBasketItem(
                    $"shipping-{i}",
                    PaymentItemType.Shipping,
                    label,
                    "Kargo",
                    shipmentFee));
            }
        }

        var paymentAddress = new PaymentAddressSnapshot(
            shippingSnapshot.FullName,
            shippingSnapshot.City,
            $"{shippingSnapshot.AddressLine}, {shippingSnapshot.District}/{shippingSnapshot.City}");

        var paymentStartResult = await paymentService.StartAsync(
            new PaymentStartRequest(order.Id, order.Total, buyerInfo, paymentAddress, basketItems),
            cancellationToken);

        if (paymentStartResult.IsFailure)
        {
            order.Cancel();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<PaymentStartResult>(PaymentsErrors.InitializationFailed);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return paymentStartResult;
    }
}
