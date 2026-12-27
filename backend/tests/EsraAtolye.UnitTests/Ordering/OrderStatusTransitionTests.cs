using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

/// <summary>
/// g7-16: hazır ürün siparişinin G7 geçişleri (sözleşme: Paid → Preparing → Shipped → Delivered; Paid ya da Preparing →
/// Cancelled). Tablo tabanlı: her başlangıç durumunda her işlem denenir; izinli olmayan her geçiş
/// Ordering.InvalidStatusTransition döner ve durum değişmez.
/// </summary>
public sealed class OrderStatusTransitionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
    private static readonly ShippingAddress Address =
        ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10");

    public enum Action
    {
        StartPreparing,
        Ship,
        ShipWithCustomOrder,
        Deliver,
        CancelProducts
    }

    private static OrderItemDraft Product() => new(OrderItemKind.Product, Guid.NewGuid(), null, "Keten Elbise", "M", 600m, 1);

    private static OrderItemDraft Custom() => new(OrderItemKind.CustomOrder, null, Guid.NewGuid(), "Özel dikim: Elbise (OZ-2026-000001)", null, 2000m, 1);

    private static Order Build(OrderStatus status, ShippingMode mode = ShippingMode.Together, bool withCustom = false)
    {
        OrderItemDraft[] items = withCustom ? [Product(), Custom()] : [Product()];
        var order = Order.Create("ES-2026-000010", Guid.NewGuid(), mode, 90m, Address, items, Now).Value;
        switch (status)
        {
            case OrderStatus.PendingPayment:
                break;
            case OrderStatus.Cancelled:
                Assert.True(order.Cancel().IsSuccess);
                break;
            default:
                Assert.True(order.MarkPaid(Now).IsSuccess);
                if (status is OrderStatus.Preparing or OrderStatus.Shipped or OrderStatus.Delivered)
                {
                    Assert.True(order.StartPreparing(Now).IsSuccess);
                }

                if (status is OrderStatus.Shipped or OrderStatus.Delivered)
                {
                    Assert.True(order.Ship("TR123456789", false, Now).IsSuccess);
                }

                if (status is OrderStatus.Delivered)
                {
                    Assert.True(order.Deliver(Now).IsSuccess);
                }

                break;
        }

        Assert.Equal(status, order.Status);
        order.ClearDomainEvents();
        return order;
    }

    private static EsraAtolye.Domain.Common.Result Apply(Order order, Action action) => action switch
    {
        Action.StartPreparing => order.StartPreparing(Now),
        Action.Ship => order.Ship("TR123456789", false, Now),
        Action.ShipWithCustomOrder => order.ShipWithCustomOrder("TR123456789", Now),
        Action.Deliver => order.Deliver(Now),
        Action.CancelProducts => order.CancelProducts(600m, Now),
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    public static TheoryData<OrderStatus, Action, OrderStatus?> Transitions()
    {
        // Beklenen sonuç: izinliyse yeni durum, değilse null.
        var allowed = new Dictionary<(OrderStatus, Action), OrderStatus>
        {
            [(OrderStatus.Paid, Action.StartPreparing)] = OrderStatus.Preparing,
            [(OrderStatus.Paid, Action.ShipWithCustomOrder)] = OrderStatus.Shipped,
            [(OrderStatus.Paid, Action.CancelProducts)] = OrderStatus.Cancelled,
            [(OrderStatus.Preparing, Action.Ship)] = OrderStatus.Shipped,
            [(OrderStatus.Preparing, Action.ShipWithCustomOrder)] = OrderStatus.Shipped,
            [(OrderStatus.Preparing, Action.CancelProducts)] = OrderStatus.Cancelled,
            [(OrderStatus.Shipped, Action.Deliver)] = OrderStatus.Delivered
        };

        var data = new TheoryData<OrderStatus, Action, OrderStatus?>();
        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            foreach (var action in Enum.GetValues<Action>())
            {
                data.Add(status, action, allowed.TryGetValue((status, action), out var to) ? to : null);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Transitions))]
    public void Every_status_and_action_follows_the_contract_table(OrderStatus from, Action action, OrderStatus? expected)
    {
        var order = Build(from);

        var result = Apply(order, action);

        if (expected is { } to)
        {
            Assert.True(result.IsSuccess, result.Error.Code);
            Assert.Equal(to, order.Status);
            var changed = Assert.IsType<OrderStatusChanged>(Assert.Single(order.DomainEvents));
            Assert.Equal(from, changed.FromStatus);
            Assert.Equal(to, changed.ToStatus);
        }
        else
        {
            Assert.True(result.IsFailure);
            Assert.Equal("Ordering.InvalidStatusTransition", result.Error.Code);
            Assert.Equal(from, order.Status);
            Assert.Empty(order.DomainEvents);
        }
    }

    [Theory]
    [InlineData(null, "Ordering.TrackingNoRequired")]
    [InlineData("   ", "Ordering.TrackingNoRequired")]
    [InlineData("TR", "Ordering.InvalidTrackingNo")]
    public void Ship_requires_a_valid_tracking_number(string? trackingNo, string code)
    {
        var order = Build(OrderStatus.Preparing);

        var result = order.Ship(trackingNo, false, Now);

        Assert.Equal(code, result.Error.Code);
        Assert.Equal(OrderStatus.Preparing, order.Status);
    }

    [Fact]
    public void Ship_trims_tracking_number_and_event_carries_it()
    {
        var order = Build(OrderStatus.Preparing);

        Assert.True(order.Ship("  TR123456789  ", false, Now).IsSuccess);

        Assert.Equal("TR123456789", order.TrackingNo);
        var changed = Assert.IsType<OrderStatusChanged>(Assert.Single(order.DomainEvents));
        Assert.Equal("TR123456789", changed.TrackingNo);
        Assert.False(changed.WithCustomOrder);
    }

    [Fact]
    public void Ship_while_waiting_for_custom_order_returns_409_code_and_keeps_status()
    {
        var order = Build(OrderStatus.Preparing, ShippingMode.Together, withCustom: true);

        var result = order.Ship("TR123456789", waitingForCustomOrder: true, Now);

        Assert.Equal("Ordering.WaitingForCustomOrder", result.Error.Code);
        Assert.Equal(OrderStatus.Preparing, order.Status);
    }

    [Fact]
    public void ShipWithCustomOrder_marks_event_and_is_only_for_Together()
    {
        var together = Build(OrderStatus.Paid, ShippingMode.Together, withCustom: true);
        Assert.True(together.ShipWithCustomOrder("TR999999999", Now).IsSuccess);
        Assert.True(Assert.IsType<OrderStatusChanged>(Assert.Single(together.DomainEvents)).WithCustomOrder);

        var separate = Build(OrderStatus.Paid, ShippingMode.Separate, withCustom: true);
        Assert.Equal("Ordering.InvalidStatusTransition", separate.ShipWithCustomOrder("TR999999999", Now).Error.Code);
    }

    [Fact]
    public void CancelProducts_event_carries_refunded_amount()
    {
        var order = Build(OrderStatus.Preparing);

        Assert.True(order.CancelProducts(690m, Now).IsSuccess);

        Assert.Equal(690m, Assert.IsType<OrderStatusChanged>(Assert.Single(order.DomainEvents)).RefundedAmount);
    }

    [Fact]
    public void Custom_only_order_has_no_product_part_to_manage()
    {
        var order = Order.Create("ES-2026-000011", Guid.NewGuid(), ShippingMode.Together, 0m, Address, [Custom()], Now).Value;
        Assert.True(order.MarkPaid(Now).IsSuccess);

        Assert.Equal("Ordering.InvalidStatusTransition", order.StartPreparing(Now).Error.Code);
        Assert.Equal("Ordering.InvalidStatusTransition", order.CancelProducts(0m, Now).Error.Code);
    }

    [Theory]
    [InlineData(ShippingMode.Together, true, "shipping-0", "shipping-0")]
    [InlineData(ShippingMode.Separate, true, "shipping-0", "shipping-1")]
    [InlineData(ShippingMode.Separate, false, "shipping-0", "shipping-0")]
    public void Shipment_ref_depends_on_mode_and_contents(ShippingMode mode, bool withProduct, string productRef, string customRef)
    {
        OrderItemDraft[] items = withProduct ? [Product(), Custom()] : [Custom()];
        var order = Order.Create("ES-2026-000012", Guid.NewGuid(), mode, 90m, Address, items, Now).Value;

        Assert.Equal(productRef, order.ShipmentRefFor(OrderItemKind.Product));
        Assert.Equal(customRef, order.ShipmentRefFor(OrderItemKind.CustomOrder));
    }
}
