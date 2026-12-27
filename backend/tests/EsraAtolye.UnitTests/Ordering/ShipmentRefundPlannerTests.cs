using EsraAtolye.Application.Ordering.Refunds;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

/// <summary>g7-16: kargo kalemi, o gönderimin bütün kalemleri iade edilince iade edilir (G7 ortak kararları).</summary>
public sealed class ShipmentRefundPlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
    private static readonly ShippingAddress Address =
        ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10");

    private static Order Build(ShippingMode mode, int products, bool withCustom)
    {
        var drafts = Enumerable.Range(0, products)
            .Select(i => new OrderItemDraft(OrderItemKind.Product, Guid.NewGuid(), null, $"Ürün {i}", "M", 500m, 1))
            .ToList();
        if (withCustom)
        {
            drafts.Add(new OrderItemDraft(OrderItemKind.CustomOrder, null, Guid.NewGuid(), "Özel dikim: Elbise (OZ-2026-000001)", null, 1200m, 1));
        }

        return Order.Create("ES-2026-000020", Guid.NewGuid(), mode, 180m, Address, drafts, Now).Value;
    }

    private static Guid[] Ids(Order order, OrderItemKind kind) => order.Items.Where(i => i.Kind == kind).Select(i => i.Id).ToArray();

    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    [Fact]
    public void Separate_custom_cancel_refunds_its_own_shipment_only()
    {
        var order = Build(ShippingMode.Separate, 1, withCustom: true);

        var refs = ShipmentRefundPlanner.ShippingRefsToRefund(order, None, Ids(order, OrderItemKind.CustomOrder));

        Assert.Equal(["shipping-1"], refs);
    }

    [Fact]
    public void Separate_product_cancel_refunds_product_shipment_only()
    {
        var order = Build(ShippingMode.Separate, 2, withCustom: true);

        var refs = ShipmentRefundPlanner.ShippingRefsToRefund(order, None, Ids(order, OrderItemKind.Product));

        Assert.Equal(["shipping-0"], refs);
    }

    [Fact]
    public void Together_shipment_is_refunded_only_when_its_last_item_is_refunded()
    {
        var order = Build(ShippingMode.Together, 1, withCustom: true);
        var custom = Ids(order, OrderItemKind.CustomOrder);
        var products = Ids(order, OrderItemKind.Product);

        Assert.Empty(ShipmentRefundPlanner.ShippingRefsToRefund(order, None, custom));

        var alreadyRefunded = custom.Select(id => id.ToString()).ToHashSet();
        Assert.Equal(["shipping-0"], ShipmentRefundPlanner.ShippingRefsToRefund(order, alreadyRefunded, products));
    }

    [Fact]
    public void Already_refunded_shipment_is_not_refunded_twice()
    {
        var order = Build(ShippingMode.Separate, 1, withCustom: true);
        var custom = Ids(order, OrderItemKind.CustomOrder);
        var refunded = custom.Select(id => id.ToString()).Append("shipping-1").ToHashSet();

        var refs = ShipmentRefundPlanner.ShippingRefsToRefund(order, refunded, Ids(order, OrderItemKind.Product));

        Assert.Equal(["shipping-0"], refs);
    }

    [Fact]
    public void Partial_refund_of_a_shipment_keeps_its_shipping_item()
    {
        var order = Build(ShippingMode.Together, 2, withCustom: false);

        var refs = ShipmentRefundPlanner.ShippingRefsToRefund(order, None, [Ids(order, OrderItemKind.Product)[0]]);

        Assert.Empty(refs);
    }
}
