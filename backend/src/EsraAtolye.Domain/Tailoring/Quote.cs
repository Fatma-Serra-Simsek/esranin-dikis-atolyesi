using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>Atölyenin özel siparişe verdiği teklif (quotes). Bir siparişte birden çok teklif olabilir (teklif yenileme).</summary>
public sealed class Quote : Entity<Guid>
{
    public const int MinDeliveryDays = 1;
    public const int MaxDeliveryDays = 120;
    public const int MaxNoteLength = 1000;

    private Quote()
    {
    }

    private Quote(
        Guid id,
        Guid customOrderId,
        decimal price,
        int deliveryDays,
        string? note,
        DateTimeOffset validUntil,
        Guid createdBy,
        DateTimeOffset createdAt) : base(id)
    {
        CustomOrderId = customOrderId;
        Price = price;
        DeliveryDays = deliveryDays;
        Note = note;
        ValidUntil = validUntil;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    public Guid CustomOrderId { get; private set; }

    public decimal Price { get; private set; }

    public int DeliveryDays { get; private set; }

    public string? Note { get; private set; }

    /// <summary>Geçerlilik sonu; süre metoda dışarıdan verilir (site ayarı G9'da gelir).</summary>
    public DateTimeOffset ValidUntil { get; private set; }

    /// <summary>Identity.users.id bağı (teklifi veren); veritabanında FK yoktur.</summary>
    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsExpiredAt(DateTimeOffset now) => now > ValidUntil;

    internal static Result<Quote> Create(
        Guid customOrderId,
        decimal price,
        int deliveryDays,
        string? note,
        DateTimeOffset validUntil,
        Guid createdBy,
        DateTimeOffset createdAt)
    {
        Guard.AgainstNullOrEmpty(createdBy);

        if (price <= 0)
        {
            return Result.Failure<Quote>(TailoringErrors.InvalidQuotePrice);
        }

        if (deliveryDays is < MinDeliveryDays or > MaxDeliveryDays)
        {
            return Result.Failure<Quote>(TailoringErrors.InvalidDeliveryDays);
        }

        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > MaxNoteLength })
        {
            return Result.Failure<Quote>(TailoringErrors.QuoteNoteTooLong);
        }

        return Result.Success(new Quote(
            Guid.NewGuid(),
            customOrderId,
            decimal.Round(price, 2, MidpointRounding.AwayFromZero),
            deliveryDays,
            trimmedNote,
            validUntil,
            createdBy,
            createdAt));
    }
}
