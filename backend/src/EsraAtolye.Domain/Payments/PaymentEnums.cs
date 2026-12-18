namespace EsraAtolye.Domain.Payments;

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    PartiallyRefunded,
    RefundFailed
}

public enum PaymentItemType
{
    OrderItem,
    Shipping
}
