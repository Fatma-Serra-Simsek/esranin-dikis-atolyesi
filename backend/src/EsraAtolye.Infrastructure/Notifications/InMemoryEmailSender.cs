using System.Collections.Concurrent;
using EsraAtolye.Application.Notifications;

namespace EsraAtolye.Infrastructure.Notifications;

public sealed record SentEmail(
    string ToEmail,
    string Subject,
    string HtmlBody,
    string TextBody);

public sealed class InMemoryEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyCollection<SentEmail> SentEmails => _sent.ToArray();

    public Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(new SentEmail(toEmail, subject, htmlBody, textBody));
        return Task.CompletedTask;
    }

    public void Clear()
    {
        while (_sent.TryDequeue(out _))
        {
        }
    }
}
