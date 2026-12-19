using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring.States;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Özel sipariş. İşi durum nesnesine devreder (State deseni); durum için switch ya da if-else yoktur.
/// Ölçüler ve teslimat adresi sipariş anındaki haliyle kopyalanır. G7'deki teklif, onay, ödeme ve
/// durum yönetimi bu metotların üzerine yazılır.
/// </summary>
public sealed class CustomOrder : AggregateRoot<Guid>
{
    private readonly List<MeasurementEntry> _measurements = [];
    private readonly List<Quote> _quotes = [];
    private readonly List<CustomOrderStatusChange> _statusHistory = [];

    private CustomOrder()
    {
    }

    private CustomOrder(
        Guid id,
        string orderNo,
        Guid userId,
        Guid designId,
        ShippingAddress shippingAddress,
        DateTimeOffset createdAt) : base(id)
    {
        OrderNo = orderNo;
        UserId = userId;
        DesignId = designId;
        ShippingAddress = shippingAddress;
        Status = CustomOrderStatus.AwaitingQuote;
        CreatedAt = createdAt;
    }

    public string OrderNo { get; private set; } = string.Empty;

    /// <summary>Identity.users.id bağı; veritabanında FK yoktur.</summary>
    public Guid UserId { get; private set; }

    public Guid DesignId { get; private set; }

    /// <summary>Ölçülerin sipariş anındaki kopyası.</summary>
    public IReadOnlyList<MeasurementEntry> Measurements => _measurements;

    public ShippingAddress ShippingAddress { get; private set; } = null!;

    public string? TrackingNo { get; private set; }

    public CustomOrderStatus Status { get; private set; }

    public IReadOnlyCollection<Quote> Quotes => _quotes;

    public IReadOnlyCollection<CustomOrderStatusChange> StatusHistory => _statusHistory;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Son verilen teklif; teklif yoksa null.</summary>
    public Quote? LatestQuote => _quotes.OrderByDescending(q => q.CreatedAt).FirstOrDefault();

    private ICustomOrderState State => CustomOrderStateRegistry.For(Status);

    /// <summary>Teklif talebi: sipariş AwaitingQuote durumunda başlar, ilk geçmiş kaydı yazılır ve QuoteRequested yayımlanır.</summary>
    public static CustomOrder Create(
        string orderNo,
        Guid userId,
        CustomDesign design,
        IEnumerable<MeasurementEntry> measurements,
        ShippingAddress shippingAddress,
        DateTimeOffset createdAt)
    {
        Guard.AgainstNullOrEmpty(orderNo);
        Guard.AgainstNullOrEmpty(userId);
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(measurements);
        ArgumentNullException.ThrowIfNull(shippingAddress);

        var order = new CustomOrder(Guid.NewGuid(), orderNo.Trim(), userId, design.Id, shippingAddress, createdAt);
        order._measurements.AddRange(measurements);
        order._statusHistory.Add(new CustomOrderStatusChange(order.Id, null, order.Status, userId, createdAt));
        order.RaiseDomainEvent(new QuoteRequested(order.Id, order.OrderNo, userId, createdAt));
        return order;
    }

    public Result<Quote> ProvideQuote(
        decimal price,
        int deliveryDays,
        string? note,
        DateTimeOffset validUntil,
        Guid changedBy,
        DateTimeOffset now) =>
        State.ProvideQuote(this, new QuoteDraft(price, deliveryDays, note, validUntil), changedBy, now);

    public Result Approve(Guid changedBy, DateTimeOffset now) => State.Approve(this, changedBy, now);

    public Result Reject(Guid changedBy, DateTimeOffset now) => State.Reject(this, changedBy, now);

    /// <summary>Yalnızca son teklifin süresi geçtiyse (arka plan işi v1.0).</summary>
    public Result Expire(Guid changedBy, DateTimeOffset now) => State.Expire(this, changedBy, now);

    public Result Cancel(Guid changedBy, DateTimeOffset now) => State.Cancel(this, changedBy, now);

    public Result MarkPaid(Guid changedBy, DateTimeOffset now) => State.MarkPaid(this, changedBy, now);

    public Result StartCutting(Guid changedBy, DateTimeOffset now) => State.StartCutting(this, changedBy, now);

    public Result StartSewing(Guid changedBy, DateTimeOffset now) => State.StartSewing(this, changedBy, now);

    public Result Ship(string? trackingNo, Guid changedBy, DateTimeOffset now) => State.Ship(this, trackingNo, changedBy, now);

    public Result Complete(Guid changedBy, DateTimeOffset now) => State.Complete(this, changedBy, now);

    /// <summary>Her geçiş geçmişe kayıt ekler ve CustomOrderStatusChanged yayımlar. Yalnızca durum sınıfları çağırır.</summary>
    internal Result TransitionTo(CustomOrderStatus toStatus, Guid changedBy, DateTimeOffset now)
    {
        Guard.AgainstNullOrEmpty(changedBy);

        var fromStatus = Status;
        Status = toStatus;
        _statusHistory.Add(new CustomOrderStatusChange(Id, fromStatus, toStatus, changedBy, now));
        RaiseDomainEvent(new CustomOrderStatusChanged(Id, OrderNo, UserId, fromStatus, toStatus, changedBy, now));
        return Result.Success();
    }

    internal Result<Quote> AddQuoteAndTransition(QuoteDraft draft, Guid changedBy, DateTimeOffset now)
    {
        var quote = Quote.Create(Id, draft.Price, draft.DeliveryDays, draft.Note, draft.ValidUntil, changedBy, now);
        if (quote.IsFailure)
        {
            return quote;
        }

        _quotes.Add(quote.Value);
        TransitionTo(CustomOrderStatus.Quoted, changedBy, now);
        RaiseDomainEvent(new QuoteProvided(Id, OrderNo, UserId, quote.Value.Id, quote.Value.Price, quote.Value.ValidUntil, now));
        return quote;
    }

    internal Result ShipWith(string trackingNo, Guid changedBy, DateTimeOffset now)
    {
        TrackingNo = trackingNo.Trim();
        return TransitionTo(CustomOrderStatus.Shipped, changedBy, now);
    }
}
