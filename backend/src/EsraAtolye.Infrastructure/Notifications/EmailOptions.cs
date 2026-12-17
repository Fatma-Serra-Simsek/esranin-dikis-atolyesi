using EsraAtolye.Application.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Notifications;

internal sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1025;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Esra'nın Dikiş Atölyesi";
    public bool UseSsl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}

internal sealed class NotificationsOptions
{
    public const string SectionName = "Notifications";

    public string WorkshopEmail { get; set; } = string.Empty;
}

internal sealed class ConfigurationNotificationSettings(
    IOptions<NotificationsOptions> notificationsOptions,
    IConfiguration configuration)
    : INotificationSettings
{
    public string WorkshopEmail => notificationsOptions.Value.WorkshopEmail;
    public string FrontendBaseUrl => configuration["Frontend:BaseUrl"] ?? "http://localhost:5173";
}
