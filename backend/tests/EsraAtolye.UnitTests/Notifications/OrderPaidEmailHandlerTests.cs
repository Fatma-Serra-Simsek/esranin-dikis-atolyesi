using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Notifications;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Notifications;

public sealed class OrderPaidEmailHandlerTests
{
    private static OrderDetailDto CreateSampleOrder(Guid orderId, Guid userId, string? customName = null) =>
        new(
            orderId,
            "ES-2026-000042",
            userId,
            OrderStatus.Paid,
            ShippingMode.Together,
            [
                new OrderItemDto(
                    Guid.NewGuid(),
                    OrderItemKind.Product,
                    Guid.NewGuid(),
                    null,
                    customName ?? "Keten <Elbise>",
                    "M",
                    600m,
                    2,
                    1200m)
            ],
            1200m,
            90m,
            1290m,
            ShippingAddress.Create(
                "Ayşe <script>Yılmaz</script>",
                "+90 555 111 22 33",
                "İstanbul",
                "Kadıköy",
                "Moda Cad. & No:10"),
            null,
            new DateTimeOffset(2026, 12, 17, 18, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 17, 18, 1, 0, TimeSpan.Zero));

    [Fact]
    public async Task Sends_customer_and_workshop_emails_with_escaped_html_and_expected_links()
    {
        var orderId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var order = CreateSampleOrder(orderId, userId);

        var sender = new RecordingEmailSender();
        var logger = new RecordingLogger<OrderPaidEmailHandler>();
        var handler = new OrderPaidEmailHandler(
            new StubOrderReader(order),
            new StubUserContactLookup(new UserContactDto(userId, "Ayşe <Test>", "musteri@example.test")),
            sender,
            new StubNotificationSettings("esra@example.test", "http://localhost:5173"),
            logger);

        await handler.Handle(new OrderPaid(orderId, order.OrderNo, userId, order.Total, DateTimeOffset.UtcNow));

        Assert.Equal(2, sender.Messages.Count);

        var customerMsg = sender.Messages[0];
        Assert.Equal("musteri@example.test", customerMsg.To);
        Assert.Equal("Siparişiniz alındı: ES-2026-000042", customerMsg.Subject);
        Assert.Contains("http://localhost:5173/siparislerim/" + orderId, customerMsg.Html);
        Assert.Contains("http://localhost:5173/siparislerim/" + orderId, customerMsg.Text);
        Assert.Contains("Keten &lt;Elbise&gt;", customerMsg.Html);
        Assert.DoesNotContain("<script>", customerMsg.Html);
        Assert.Contains("Moda Cad. &amp; No:10", customerMsg.Html);
        Assert.Contains("1.290,00 TL", customerMsg.Text);

        var workshopMsg = sender.Messages[1];
        Assert.Equal("esra@example.test", workshopMsg.To);
        Assert.Equal("Yeni sipariş: ES-2026-000042", workshopMsg.Subject);
        Assert.Contains("Ayşe &lt;Test&gt;", workshopMsg.Html);
        Assert.Contains("http://localhost:5173/panel/siparisler", workshopMsg.Html);
        Assert.Contains("http://localhost:5173/panel/siparisler", workshopMsg.Text);
        Assert.Empty(logger.Errors);
    }

    [Fact]
    public async Task Email_failure_does_not_throw_and_logs_order_number_without_personal_data()
    {
        var orderId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var order = CreateSampleOrder(orderId, userId);

        var logger = new RecordingLogger<OrderPaidEmailHandler>();
        var handler = new OrderPaidEmailHandler(
            new StubOrderReader(order),
            new StubUserContactLookup(new UserContactDto(userId, "Ayşe Yılmaz", "gizli-musteri@example.test")),
            new ThrowingEmailSender(),
            new StubNotificationSettings("gizli-esra@example.test", "http://localhost:5173"),
            logger);

        var exception = await Record.ExceptionAsync(() =>
            handler.Handle(new OrderPaid(orderId, order.OrderNo, userId, order.Total, DateTimeOffset.UtcNow)));

        Assert.Null(exception);
        Assert.Equal(2, logger.Errors.Count);
        foreach (var entry in logger.Errors)
        {
            Assert.Contains("ES-2026-000042", entry.Args.Select(a => a?.ToString()));
            Assert.DoesNotContain("gizli-musteri@example.test", entry.Message);
            Assert.DoesNotContain("gizli-esra@example.test", entry.Message);
            Assert.DoesNotContain("Moda Cad.", entry.Message);
            Assert.DoesNotContain("gizli-musteri@example.test", entry.Args.Select(a => a?.ToString()));
            Assert.DoesNotContain("gizli-esra@example.test", entry.Args.Select(a => a?.ToString()));
        }
    }

    private sealed record SentItem(string To, string Subject, string Html, string Text);

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<SentItem> Messages { get; } = [];

        public Task SendAsync(string toEmail, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
        {
            Messages.Add(new SentItem(toEmail, subject, htmlBody, textBody));
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingEmailSender : IEmailSender
    {
        public Task SendAsync(string toEmail, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("SMTP sunucusuna ulaşılamıyor.");
    }

    private sealed class StubOrderReader(OrderDetailDto order) : IOrderReader
    {
        public Task<OrderDetailDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OrderDetailDto?>(orderId == order.Id ? order : null);
    }

    private sealed class StubUserContactLookup(UserContactDto contact) : IUserContactLookup
    {
        public Task<UserContactDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserContactDto?>(userId == contact.UserId ? contact : null);
    }

    private sealed class StubNotificationSettings(string workshopEmail, string frontendBaseUrl) : INotificationSettings
    {
        public string WorkshopEmail => workshopEmail;
        public string FrontendBaseUrl => frontendBaseUrl;
    }

    private sealed record LogEntry(string Message, object?[] Args);

    private sealed class RecordingLogger<T> : IAppLogger<T>
    {
        public List<LogEntry> Errors { get; } = [];

        public void LogWarning(string message, params object?[] args) { }

        public void LogError(Exception? exception, string message, params object?[] args) =>
            Errors.Add(new LogEntry(message, args));
    }
}
