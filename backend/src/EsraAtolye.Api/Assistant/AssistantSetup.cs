using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using EsraAtolye.Application.Assistant;
using EsraAtolye.Infrastructure.Assistant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Api.Assistant;

/// <summary>Asistan servisinin typed HttpClient'ı ve sohbet ucunun hız sınırı (g8-04).</summary>
public static class AssistantSetup
{
    public const string ChatRateLimitPolicy = "assistant-chat";

    public static IServiceCollection AddAssistantApi(this IServiceCollection services)
    {
        services.AddHttpClient<IAssistantClient, PythonAssistantAdapter>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<AssistantOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            // Akışın tamamı için üst sınır; ilk parça için 10 sn kuralı Adapter'dadır.
            client.Timeout = TimeSpan.FromMinutes(2);
        });

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(ChatRateLimitPolicy, httpContext =>
            {
                var options = httpContext.RequestServices.GetRequiredService<IOptions<AssistantOptions>>().Value.RateLimit;
                return RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.WindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
            limiter.OnRejected = WriteRateLimitProblemAsync;
        });

        return services;
    }

    /// <summary>Girişli kullanıcıda kullanıcı kimliği, misafirde IP adresi.</summary>
    internal static string PartitionKey(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return userId is not null
            ? $"user:{userId}"
            : $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor"}";
    }

    private static async ValueTask WriteRateLimitProblemAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : httpContext.RequestServices.GetRequiredService<IOptions<AssistantOptions>>().Value.RateLimit.WindowSeconds;

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var problem = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc6585#section-4",
            Title = "Çok fazla istek",
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Çok sık mesaj gönderdiniz. Bir dakika sonra tekrar deneyin."
        };
        problem.Extensions["code"] = "Assistant.RateLimited";
        problem.Extensions["traceId"] = System.Diagnostics.Activity.Current?.Id ?? httpContext.TraceIdentifier;

        await httpContext.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", cancellationToken);
    }
}
