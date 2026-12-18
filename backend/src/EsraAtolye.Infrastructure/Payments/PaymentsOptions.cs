using EsraAtolye.Application.Payments;
using Microsoft.Extensions.Configuration;

namespace EsraAtolye.Infrastructure.Payments;

public sealed class PaymentsOptions
{
    public const string SectionName = "Payments";

    public string Provider { get; set; } = "Iyzico";
}

public sealed class IyzicoOptions
{
    public const string SectionName = "Iyzico";

    public string BaseUrl { get; set; } = "https://sandbox-api.iyzipay.com";

    public string ApiKey { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;
}

internal sealed class ConfigurationPaymentUrls(IConfiguration configuration) : IPaymentUrls
{
    public string CallbackUrl
    {
        get
        {
            var apiBase = configuration["Api:PublicBaseUrl"];
            if (string.IsNullOrWhiteSpace(apiBase))
            {
                apiBase = "http://localhost:5080";
            }

            return $"{apiBase.TrimEnd('/')}/api/payments/iyzico/callback";
        }
    }

    public string FrontendBaseUrl
    {
        get
        {
            var frontendBase = configuration["Frontend:BaseUrl"];
            return string.IsNullOrWhiteSpace(frontendBase) ? "http://localhost:5173" : frontendBase.TrimEnd('/');
        }
    }
}
