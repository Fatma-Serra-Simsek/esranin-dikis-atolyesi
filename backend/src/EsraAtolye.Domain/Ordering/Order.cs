using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed class Order : AggregateRoot<Guid>
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    private Order(
        Guid id,
        string orderNo,
        Guid userId,
        ShippingMode shippingMode,
        decimal subtotal,
        decimal shippingFee,
        decimal total,
        ShippingAddress shippingAddress,
        DateTimeOffset createdAt) : base(id)
    {
        OrderNo = orderNo;
        UserId = userId;
        Status = OrderStatus.PendingPayment;
        ShippingMode = shippingMode;
        Subtotal = subtotal;
        ShippingFee = shippingFee;
        Total = total;
        ShippingAddress = shippingAddress;
        CreatedAt = createdAt;
    }

    public string OrderNo { get; private set; } = string.Empty;

    /// <summary>Identity.users.id bağı; veritabanında FK yoktur.</summary>
    public Guid UserId { get; private set; }

    public OrderStatus Status { get; private set; }

    public ShippingMode ShippingMode { get; private set; }

    public decimal Subtotal { get; private set; }

    public decimal ShippingFee { get; private set; }

    public decimal Total { get; private set; }

    public ShippingAddress ShippingAddress { get; private set; } = null!;

    public string? TrackingNo { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items;

    public static Result<Order> Create(
        string orderNo,
        Guid userId,
        ShippingMode shippingMode,
        decimal shippingFee,
        ShippingAddress shippingAddress,
        IReadOnlyCollection<OrderItemDraft> items,
        DateTimeOffset createdAt,
        Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(orderNo);
        Guard.AgainstNullOrEmpty(userId);
        Guard.AgainstNegative(shippingFee);
        ArgumentNullException.ThrowIfNull(shippingAddress);
        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            return Result.Failure<Order>(OrderingErrors.EmptyOrderItems);
        }

        var orderId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        var createdItems = items.Select(d => OrderItem.FromDraft(orderId, d)).ToList();

        var subtotal = decimal.Round(createdItems.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
        var roundedShipping = decimal.Round(shippingFee, 2, MidpointRounding.AwayFromZero);
        var total = decimal.Round(subtotal + roundedShipping, 2, MidpointRounding.AwayFromZero);

        var order = new Order(
            orderId,
            orderNo.Trim(),
            userId,
            shippingMode,
            subtotal,
            roundedShipping,
            total,
            shippingAddress,
            createdAt);

        order._items.AddRange(createdItems);
        return Result.Success(order);
    }

    public Result MarkPaid(DateTimeOffset paidAt)
    {
        if (Status != OrderStatus.PendingPayment)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        Status = OrderStatus.Paid;
        PaidAt = paidAt;
        RaiseDomainEvent(new OrderPaid(Id, OrderNo, UserId, Total, paidAt));
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status != OrderStatus.PendingPayment)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        Status = OrderStatus.Cancelled;
        return Result.Success();
    }

    public Result RecordRefundedPayment(DateTimeOffset paidAt)
    {
        if (Status is not (OrderStatus.PendingPayment or OrderStatus.Cancelled))
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        Status = OrderStatus.Cancelled;
        PaidAt = paidAt;
        return Result.Success();
    }

    /// <summary>Gönderim türüne göre kalemleri gönderim gruplarına böler.</summary>
    public IReadOnlyList<(string Label, decimal Subtotal)> GetShipments()
    {
        var hasProducts = _items.Any(i => i.Kind == OrderItemKind.Product);
        var hasCustomOrders = _items.Any(i => i.Kind == OrderItemKind.CustomOrder);

        if (ShippingMode == ShippingMode.Separate && hasProducts && hasCustomOrders)
        {
            var productSubtotal = decimal.Round(
                _items.Where(i => i.Kind == OrderItemKind.Product).Sum(i => i.LineTotal),
                2,
                MidpointRounding.AwayFromZero);
            var customSubtotal = decimal.Round(
                _items.Where(i => i.Kind == OrderItemKind.CustomOrder).Sum(i => i.LineTotal),
                2,
                MidpointRounding.AwayFromZero);
            return [("Kargo", productSubtotal), ("Kargo (özel dikim)", customSubtotal)];
        }

        return [("Kargo", Subtotal)];
    }
}
