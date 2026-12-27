using EsraAtolye.Application.Assistant;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Assistant;

/// <summary>
/// Asistan parçalarını text/event-stream olarak yazar (sözleşme 0.4.0): Text → data:, Fallback → event: fallback,
/// Error → event: error; akış her zaman event: done ile biter. Her parça hemen gönderilir, yanıt tamponlanmaz.
/// </summary>
public sealed class AssistantStreamResult(IAsyncEnumerable<AssistantChunk> chunks) : IActionResult
{
    public async Task ExecuteResultAsync(ActionContext context)
    {
        var httpContext = context.HttpContext;
        var response = httpContext.Response;
        var cancellationToken = httpContext.RequestAborted;

        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache";
        response.Headers["X-Accel-Buffering"] = "no";
        httpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        try
        {
            await response.StartAsync(cancellationToken);
            await foreach (var chunk in chunks.WithCancellation(cancellationToken))
            {
                var frame = chunk.Kind switch
                {
                    AssistantChunkKind.Fallback => Event("fallback", chunk.Text),
                    AssistantChunkKind.Error => Event("error", string.Empty),
                    _ => Data(chunk.Text)
                };
                await response.WriteAsync(frame, cancellationToken);
                await response.Body.FlushAsync(cancellationToken);
            }

            await response.WriteAsync(Event("done", string.Empty), cancellationToken);
            await response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // İstemci bağlantıyı kapattı; iptal servise de iletildi.
        }
    }

    internal static string Data(string text) =>
        string.Concat(text.Split('\n').Select(line => $"data: {line}\n")) + "\n";

    internal static string Event(string name, string text) => $"event: {name}\n" + Data(text);
}
