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

    public const int MinTrackingNoLength = 3;
    public const int MaxTrackingNoLength = 40;

    /// <summary>Kargo kaleminin ödeme kalemindeki anahtarı (payment_items.item_ref); ilk gönderim hazır ürünler ya da tek gönderimdir.</summary>
    public const string ProductShipmentRef = "shipping-0";

    /// <summary>Separate siparişte özel dikim gönderiminin kargo anahtarı.</summary>
    public const string CustomOrderShipmentRef = "shipping-1";

    public bool HasProductItems => _items.Any(i => i.Kind == OrderItemKind.Product);

    public bool HasCustomOrderItems => _items.Any(i => i.Kind == OrderItemKind.CustomOrder);

    /// <summary>Hazır ürün ve özel dikim iki ayrı gönderimle mi gidiyor (Separate ve iki tür de var).</summary>
    public bool HasSeparateShipments => ShippingMode == ShippingMode.Separate && HasProductItems && HasCustomOrderItems;

    /// <summary>Kalemin ait olduğu gönderimin kargo anahtarı (g7-03).</summary>
    public string ShipmentRefFor(OrderItemKind kind) =>
        HasSeparateShipments && kind == OrderItemKind.CustomOrder ? CustomOrderShipmentRef : ProductShipmentRef;

    /// <summary>Hazır ürün kısmını hazırlamaya alır (Paid → Preparing).</summary>
    public Result StartPreparing(DateTimeOffset now) =>
        Status == OrderStatus.Paid && HasProductItems
            ? TransitionTo(OrderStatus.Preparing, null, false, now)
            : Result.Failure(OrderingErrors.InvalidStatusTransition);

    /// <summary>
    /// Hazır ürün kısmını kargoya verir (Preparing → Shipped). Together siparişinde özel dikim henüz kargolanmadıysa
    /// waitingForCustomOrder true gelir ve 409 Ordering.WaitingForCustomOrder döner.
    /// </summary>
    public Result Ship(string? trackingNo, bool waitingForCustomOrder, DateTimeOffset now)
    {
        if (Status != OrderStatus.Preparing || !HasProductItems)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        if (waitingForCustomOrder)
        {
            return Result.Failure(OrderingErrors.WaitingForCustomOrder);
        }

        var tracking = NormalizeTrackingNo(trackingNo);
        return tracking.IsFailure
            ? Result.Failure(tracking.Error)
            : TransitionTo(OrderStatus.Shipped, tracking.Value, false, now);
    }

    /// <summary>
    /// Together siparişinde özel dikim kargoya verilince hazır ürün kısmı aynı takip numarasıyla Shipped olur
    /// (Paid ya da Preparing durumundan; G7 ortak kararları).
    /// </summary>
    public Result ShipWithCustomOrder(string trackingNo, DateTimeOffset now)
    {
        if (Status is not (OrderStatus.Paid or OrderStatus.Preparing) || !HasProductItems || ShippingMode != ShippingMode.Together)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        var tracking = NormalizeTrackingNo(trackingNo);
        return tracking.IsFailure
            ? Result.Failure(tracking.Error)
            : TransitionTo(OrderStatus.Shipped, tracking.Value, true, now);
    }

    /// <summary>Hazır ürün kısmı teslim edildi (Shipped → Delivered).</summary>
    public Result Deliver(DateTimeOffset now) =>
        Status == OrderStatus.Shipped
            ? TransitionTo(OrderStatus.Delivered, TrackingNo, false, now)
            : Result.Failure(OrderingErrors.InvalidStatusTransition);

    /// <summary>
    /// Ödenmiş hazır ürün kısmını iptal eder (Paid ya da Preparing → Cancelled; BR-06). İade bu metottan önce yapılır;
    /// iade başarısızsa çağrılmaz. refundedAmount e-postada gösterilir.
    /// </summary>
    public Result CancelProducts(decimal refundedAmount, DateTimeOffset now)
    {
        if (Status is not (OrderStatus.Paid or OrderStatus.Preparing) || !HasProductItems)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        return TransitionTo(OrderStatus.Cancelled, null, false, now, refundedAmount);
    }

    private Result TransitionTo(
        OrderStatus toStatus,
        string? trackingNo,
        bool withCustomOrder,
        DateTimeOffset now,
        decimal? refundedAmount = null)
    {
        var fromStatus = Status;
        Status = toStatus;
        if (toStatus == OrderStatus.Shipped)
        {
            TrackingNo = trackingNo;
        }

        RaiseDomainEvent(new OrderStatusChanged(
            Id,
            OrderNo,
            UserId,
            fromStatus,
            toStatus,
            TrackingNo,
            withCustomOrder,
            refundedAmount,
            now));
        return Result.Success();
    }

    private static Result<string> NormalizeTrackingNo(string? trackingNo)
    {
        if (string.IsNullOrWhiteSpace(trackingNo))
        {
            return Result.Failure<string>(OrderingErrors.TrackingNoRequired);
        }

        var trimmed = trackingNo.Trim();
        return trimmed.Length is < MinTrackingNoLength or > MaxTrackingNoLength
            ? Result.Failure<string>(OrderingErrors.InvalidTrackingNo)
            : Result.Success(trimmed);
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
