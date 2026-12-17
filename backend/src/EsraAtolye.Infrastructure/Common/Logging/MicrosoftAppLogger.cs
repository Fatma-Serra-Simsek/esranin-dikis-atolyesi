using EsraAtolye.Application.Common.Logging;
using Microsoft.Extensions.Logging;

namespace EsraAtolye.Infrastructure.Common.Logging;

internal sealed class MicrosoftAppLogger<TCategory>(ILogger<TCategory> logger) : IAppLogger<TCategory>
{
    public void LogWarning(string message, params object?[] args) =>
        logger.LogWarning(message, args);

    public void LogError(Exception? exception, string message, params object?[] args)
    {
        if (exception is null)
        {
            logger.LogError(message, args);
        }
        else
        {
            logger.LogError(exception, message, args);
        }
    }
}
