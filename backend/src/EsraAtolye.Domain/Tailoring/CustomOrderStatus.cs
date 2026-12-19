namespace EsraAtolye.Domain.Tailoring;

/// <summary>Özel sipariş durumları; sözleşmedeki CustomOrderStatus değerleriyle birebir (on bir değer).</summary>
public enum CustomOrderStatus
{
    AwaitingQuote,
    Quoted,
    Approved,
    Paid,
    Cutting,
    Sewing,
    Shipped,
    Completed,
    Rejected,
    Cancelled,
    Expired
}
