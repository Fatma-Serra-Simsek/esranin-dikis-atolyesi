namespace EsraAtolye.Domain.Payments;

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    PartiallyRefunded
}

public enum PaymentItemType
{
    OrderItem,
    Shipping
}
