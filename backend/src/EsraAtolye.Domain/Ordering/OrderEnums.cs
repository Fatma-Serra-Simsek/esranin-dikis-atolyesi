namespace EsraAtolye.Domain.Ordering;

public enum OrderStatus
{
    PendingPayment,
    Paid,
    Preparing,
    Shipped,
    Delivered,
    Cancelled
}

public enum OrderItemKind
{
    Product,
    CustomOrder
}
