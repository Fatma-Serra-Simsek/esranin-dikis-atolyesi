using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.UnitTests.Tailoring;

public sealed class CustomOrderStateTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ValidUntil = CreatedAt.AddDays(3);
    private static readonly DateTimeOffset BeforeExpiry = CreatedAt.AddDays(1);
    private static readonly DateTimeOffset AfterExpiry = CreatedAt.AddDays(4);
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid WorkshopId = Guid.NewGuid();

    public enum Operation
    {
        ProvideQuote,
        Approve,
        Reject,
        Expire,
        Cancel,
        MarkPaid,
        StartCutting,
        StartSewing,
        Ship,
        Complete
    }

    /// <summary>İzinli geçişler: (durum, işlem) → yeni durum. Tabloda olmayan her çift reddedilir.</summary>
    private static readonly Dictionary<(CustomOrderStatus, Operation), CustomOrderStatus> Allowed = new()
    {
        [(CustomOrderStatus.AwaitingQuote, Operation.ProvideQuote)] = CustomOrderStatus.Quoted,
        [(CustomOrderStatus.AwaitingQuote, Operation.Cancel)] = CustomOrderStatus.Cancelled,
        [(CustomOrderStatus.Quoted, Operation.ProvideQuote)] = CustomOrderStatus.Quoted,
        [(CustomOrderStatus.Quoted, Operation.Approve)] = CustomOrderStatus.Approved,
        [(CustomOrderStatus.Quoted, Operation.Reject)] = CustomOrderStatus.Rejected,
        [(CustomOrderStatus.Quoted, Operation.Expire)] = CustomOrderStatus.Expired,
        [(CustomOrderStatus.Quoted, Operation.Cancel)] = CustomOrderStatus.Cancelled,
        [(CustomOrderStatus.Approved, Operation.MarkPaid)] = CustomOrderStatus.Paid,
        [(CustomOrderStatus.Approved, Operation.Cancel)] = CustomOrderStatus.Cancelled,
        [(CustomOrderStatus.Paid, Operation.StartCutting)] = CustomOrderStatus.Cutting,
        [(CustomOrderStatus.Paid, Operation.Cancel)] = CustomOrderStatus.Cancelled,
        [(CustomOrderStatus.Cutting, Operation.StartSewing)] = CustomOrderStatus.Sewing,
        [(CustomOrderStatus.Sewing, Operation.Ship)] = CustomOrderStatus.Shipped,
        [(CustomOrderStatus.Shipped, Operation.Complete)] = CustomOrderStatus.Completed
    };

    public static TheoryData<CustomOrderStatus, Operation> EveryCell()
    {
        var data = new TheoryData<CustomOrderStatus, Operation>();
        foreach (var status in Enum.GetValues<CustomOrderStatus>())
        {
            foreach (var operation in Enum.GetValues<Operation>())
            {
                data.Add(status, operation);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryCell))]
    public void Every_status_allows_only_its_own_operations(CustomOrderStatus status, Operation operation)
    {
        var order = OrderIn(status);
        var historyCount = order.StatusHistory.Count;
        order.ClearDomainEvents();

        var result = Apply(order, operation);

        if (Allowed.TryGetValue((status, operation), out var expected))
        {
            Assert.True(result.IsSuccess, $"{status} durumunda {operation} izinli olmalı.");
            Assert.Equal(expected, order.Status);
            Assert.Equal(historyCount + 1, order.StatusHistory.Count);
            var last = order.StatusHistory.Last();
            Assert.Equal(status, last.FromStatus);
            Assert.Equal(expected, last.ToStatus);
            Assert.Contains(order.DomainEvents, e => e is CustomOrderStatusChanged changed
                && changed.FromStatus == status && changed.ToStatus == expected);
        }
        else
        {
            Assert.True(result.IsFailure, $"{status} durumunda {operation} reddedilmeli.");
            Assert.Equal("Tailoring.InvalidStatusTransition", result.Error.Code);
            Assert.Equal(status, order.Status);
            Assert.Equal(historyCount, order.StatusHistory.Count);
            Assert.Empty(order.DomainEvents);
        }
    }

    [Fact]
    public void Create_starts_in_AwaitingQuote_with_first_history_and_QuoteRequested()
    {
        var order = NewOrder();

        Assert.Equal(CustomOrderStatus.AwaitingQuote, order.Status);
        var first = Assert.Single(order.StatusHistory);
        Assert.Null(first.FromStatus);
        Assert.Equal(CustomOrderStatus.AwaitingQuote, first.ToStatus);
        Assert.Equal(CustomerId, first.ChangedBy);
        Assert.Equal(CreatedAt, first.ChangedAt);
        var requested = Assert.IsType<QuoteRequested>(Assert.Single(order.DomainEvents));
        Assert.Equal(order.OrderNo, requested.OrderNo);
    }

    [Fact]
    public void Create_copies_measurements_and_address()
    {
        var order = NewOrder();

        Assert.Equal([new MeasurementEntry("waist", 72m), new MeasurementEntry("hip", 98m)], order.Measurements);
        Assert.Equal("Kadıköy", order.ShippingAddress.District);
    }

    [Fact]
    public void Expired_quote_cannot_be_approved()
    {
        var order = OrderIn(CustomOrderStatus.Quoted);

        var result = order.Approve(CustomerId, AfterExpiry);

        Assert.Equal("Tailoring.QuoteExpired", result.Error.Code);
        Assert.Equal(CustomOrderStatus.Quoted, order.Status);
    }

    [Fact]
    public void Quote_cannot_expire_before_its_valid_until()
    {
        var order = OrderIn(CustomOrderStatus.Quoted);

        var result = order.Expire(WorkshopId, BeforeExpiry);

        Assert.Equal("Tailoring.QuoteNotExpired", result.Error.Code);
        Assert.Equal(CustomOrderStatus.Quoted, order.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Shipping_without_tracking_number_is_rejected(string? trackingNo)
    {
        var order = OrderIn(CustomOrderStatus.Sewing);

        var result = order.Ship(trackingNo, WorkshopId, BeforeExpiry);

        Assert.Equal("Tailoring.TrackingNoRequired", result.Error.Code);
        Assert.Equal(CustomOrderStatus.Sewing, order.Status);
        Assert.Null(order.TrackingNo);
    }

    [Fact]
    public void Ship_stores_the_tracking_number()
    {
        var order = OrderIn(CustomOrderStatus.Sewing);

        Assert.True(order.Ship(" YK123456789TR ", WorkshopId, BeforeExpiry).IsSuccess);
        Assert.Equal("YK123456789TR", order.TrackingNo);
    }

    [Theory]
    [InlineData(CustomOrderStatus.Cutting)]
    [InlineData(CustomOrderStatus.Sewing)]
    [InlineData(CustomOrderStatus.Shipped)]
    [InlineData(CustomOrderStatus.Completed)]
    public void Cancel_is_rejected_from_cutting_onwards(CustomOrderStatus status)
    {
        var order = OrderIn(status);

        Assert.Equal("Tailoring.InvalidStatusTransition", order.Cancel(CustomerId, BeforeExpiry).Error.Code);
    }

    [Fact]
    public void ProvideQuote_adds_a_quote_records_history_and_raises_QuoteProvided()
    {
        var order = NewOrder();
        order.ClearDomainEvents();

        var quote = order.ProvideQuote(2150m, 14, "Astar dahil.", ValidUntil, WorkshopId, CreatedAt).Value;

        Assert.Same(quote, Assert.Single(order.Quotes));
        Assert.Equal(WorkshopId, quote.CreatedBy);
        Assert.Equal(WorkshopId, order.StatusHistory.Last().ChangedBy);
        Assert.Contains(order.DomainEvents, e => e is QuoteProvided provided && provided.QuoteId == quote.Id);
        Assert.Contains(order.DomainEvents, e => e is CustomOrderStatusChanged);
    }

    [Fact]
    public void Quote_can_be_renewed_and_the_latest_quote_counts()
    {
        var order = OrderIn(CustomOrderStatus.Quoted);

        var renewed = order.ProvideQuote(2300m, 10, null, AfterExpiry.AddDays(3), WorkshopId, AfterExpiry).Value;

        Assert.Equal(2, order.Quotes.Count);
        Assert.Same(renewed, order.LatestQuote);
        Assert.True(order.Approve(CustomerId, AfterExpiry.AddDays(1)).IsSuccess);
    }

    [Theory]
    [InlineData(0, 14, "Tailoring.InvalidQuotePrice")]
    [InlineData(100, 0, "Tailoring.InvalidDeliveryDays")]
    [InlineData(100, 121, "Tailoring.InvalidDeliveryDays")]
    public void Invalid_quote_is_rejected_and_status_is_unchanged(int price, int deliveryDays, string code)
    {
        var order = NewOrder();

        var result = order.ProvideQuote(price, deliveryDays, null, ValidUntil, WorkshopId, CreatedAt);

        Assert.Equal(code, result.Error.Code);
        Assert.Equal(CustomOrderStatus.AwaitingQuote, order.Status);
        Assert.Empty(order.Quotes);
    }

    [Fact]
    public void Quote_note_longer_than_1000_characters_is_rejected()
    {
        var order = NewOrder();

        var result = order.ProvideQuote(100m, 7, new string('a', 1001), ValidUntil, WorkshopId, CreatedAt);

        Assert.Equal("Tailoring.QuoteNoteTooLong", result.Error.Code);
    }

    private static CustomOrder NewOrder()
    {
        var dress = TestTemplates.Dress();
        var builder = new CustomDesignBuilder(CustomerId, CreatedAt)
            .WithTemplate(dress)
            .WithFabric(Guid.NewGuid())
            .WithMeasurements([new("bust", 90m), new("waist", 72m), new("hip", 98m), new("shoulder-width", 40m), new("shoulder-to-ankle", 130m)]);
        foreach (var optionId in TestTemplates.Defaults(dress))
        {
            builder.WithOption(optionId);
        }

        var design = builder.Build().Value.Design;
        var address = ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10");
        return CustomOrder.Create(
            "OZ-2026-000001",
            CustomerId,
            design,
            [new MeasurementEntry("waist", 72m), new MeasurementEntry("hip", 98m)],
            address,
            CreatedAt);
    }

    /// <summary>Siparişi izinli geçişlerle istenen duruma getirir.</summary>
    private static CustomOrder OrderIn(CustomOrderStatus status)
    {
        var order = NewOrder();
        if (status == CustomOrderStatus.AwaitingQuote)
        {
            return order;
        }

        if (status == CustomOrderStatus.Cancelled)
        {
            Ensure(order.Cancel(CustomerId, CreatedAt));
            return order;
        }

        Ensure(order.ProvideQuote(2150m, 14, null, ValidUntil, WorkshopId, CreatedAt));
        CustomOrderStatus[] path =
        [
            CustomOrderStatus.Quoted,
            CustomOrderStatus.Approved,
            CustomOrderStatus.Paid,
            CustomOrderStatus.Cutting,
            CustomOrderStatus.Sewing,
            CustomOrderStatus.Shipped,
            CustomOrderStatus.Completed
        ];

        if (status == CustomOrderStatus.Rejected)
        {
            Ensure(order.Reject(CustomerId, BeforeExpiry));
            return order;
        }

        if (status == CustomOrderStatus.Expired)
        {
            Ensure(order.Expire(WorkshopId, AfterExpiry));
            return order;
        }

        foreach (var step in path.Skip(1).TakeWhile(_ => order.Status != status))
        {
            var result = step switch
            {
                CustomOrderStatus.Approved => order.Approve(CustomerId, BeforeExpiry),
                CustomOrderStatus.Paid => order.MarkPaid(CustomerId, BeforeExpiry),
                CustomOrderStatus.Cutting => order.StartCutting(WorkshopId, BeforeExpiry),
                CustomOrderStatus.Sewing => order.StartSewing(WorkshopId, BeforeExpiry),
                CustomOrderStatus.Shipped => order.Ship("YK123456789TR", WorkshopId, BeforeExpiry),
                _ => order.Complete(WorkshopId, BeforeExpiry)
            };
            Ensure(result);
        }

        Assert.Equal(status, order.Status);
        return order;
    }

    /// <summary>İşlemi uygular. Expire için süre geçmiş, diğerleri için süre içindeki zaman kullanılır.</summary>
    private static Result Apply(CustomOrder order, Operation operation) => operation switch
    {
        Operation.ProvideQuote => order.ProvideQuote(1800m, 10, null, AfterExpiry.AddDays(3), WorkshopId, BeforeExpiry),
        Operation.Approve => order.Approve(CustomerId, BeforeExpiry),
        Operation.Reject => order.Reject(CustomerId, BeforeExpiry),
        Operation.Expire => order.Expire(WorkshopId, AfterExpiry),
        Operation.Cancel => order.Cancel(CustomerId, BeforeExpiry),
        Operation.MarkPaid => order.MarkPaid(CustomerId, BeforeExpiry),
        Operation.StartCutting => order.StartCutting(WorkshopId, BeforeExpiry),
        Operation.StartSewing => order.StartSewing(WorkshopId, BeforeExpiry),
        Operation.Ship => order.Ship("YK123456789TR", WorkshopId, BeforeExpiry),
        _ => order.Complete(WorkshopId, BeforeExpiry)
    };

    private static void Ensure(Result result) => Assert.True(result.IsSuccess, result.Error.Message);
}
