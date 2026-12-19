using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Özel sipariş durum geçmişi kaydı (custom_order_status_history). İlk kayıtta FromStatus boştur.</summary>
public sealed class CustomOrderStatusChange : Entity<Guid>
{
    private CustomOrderStatusChange()
    {
    }

    internal CustomOrderStatusChange(
        Guid customOrderId,
        CustomOrderStatus? fromStatus,
        CustomOrderStatus toStatus,
        Guid changedBy,
        DateTimeOffset changedAt) : base(Guid.NewGuid())
    {
        CustomOrderId = customOrderId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
    }

    public Guid CustomOrderId { get; private set; }

    public CustomOrderStatus? FromStatus { get; private set; }

    public CustomOrderStatus ToStatus { get; private set; }

    /// <summary>Identity.users.id bağı (işlemi yapan); veritabanında FK yoktur.</summary>
    public Guid ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }
}
