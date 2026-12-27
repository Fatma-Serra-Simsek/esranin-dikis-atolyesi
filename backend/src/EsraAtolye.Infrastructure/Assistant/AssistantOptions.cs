using EsraAtolye.Application.Assistant;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Assistant;

/// <summary>Assistant yapılandırma bölümü (g8-04).</summary>
public sealed class AssistantOptions
{
    public const string SectionName = "Assistant";

    /// <summary>Asistan açık mı. G9'da site_settings'e taşınır (IAssistantSettings'i çağıranlar değişmez).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Python asistan servisinin taban adresi.</summary>
    public string BaseUrl { get; set; } = "http://127.0.0.1:8001";

    /// <summary>İlk yanıt parçasının en geç geleceği süre; aşılırsa yedek mesaj gönderilir.</summary>
    public int FirstChunkTimeoutSeconds { get; set; } = 10;

    public RateLimitOptions RateLimit { get; set; } = new();

    public sealed class RateLimitOptions
    {
        /// <summary>Pencere başına mesaj sayısı (dakikada 10).</summary>
        public int PermitLimit { get; set; } = 10;

        public int WindowSeconds { get; set; } = 60;
    }
}

internal sealed class ConfigurationAssistantSettings(IOptionsMonitor<AssistantOptions> options) : IAssistantSettings
{
    public bool Enabled => options.CurrentValue.Enabled;
}
