namespace EsraAtolye.Application.Common.Logging;

public interface IAppLogger<TCategory>
{
    void LogWarning(string message, params object?[] args);

    void LogError(Exception? exception, string message, params object?[] args);
}
