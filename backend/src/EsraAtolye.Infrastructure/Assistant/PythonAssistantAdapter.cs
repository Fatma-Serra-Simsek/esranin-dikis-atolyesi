using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsraAtolye.Application.Assistant;
using EsraAtolye.Application.Common.Logging;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Assistant;

/// <summary>
/// IAssistantClient'ın Python (FastAPI) servisine bağlanan uygulaması (Adapter deseni, g8-04).
/// İlk parça <see cref="AssistantOptions.FirstChunkTimeoutSeconds"/> içinde gelmezse, bağlantı kurulamazsa ya da
/// servis başarısız bir durum kodu dönerse tek bir yedek mesaj üretir; akış başladıktan sonra kesilirse Error üretir.
/// Mesaj metni loglanmaz.
/// </summary>
public sealed class PythonAssistantAdapter(
    HttpClient httpClient,
    IOptionsMonitor<AssistantOptions> options,
    IAppLogger<PythonAssistantAdapter> logger) : IAssistantClient
{
    // Python servisinin ChatMessage.content sınırı.
    internal const int MaxContentLength = 4000;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public async IAsyncEnumerable<AssistantChunk> StreamAsync(
        string message,
        IReadOnlyList<ChatHistoryMessage> history,
        IReadOnlyList<FaqEntry> faqs,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var firstChunkTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        firstChunkTimeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.CurrentValue.FirstChunkTimeoutSeconds)));

        var (response, openFailure) = await OpenAsync(message, history, faqs, firstChunkTimeout.Token, cancellationToken);
        if (response is null)
        {
            logger.LogWarning("Asistan servisi yanıt vermedi ({Reason}); yedek mesaj gönderildi.", openFailure);
            yield return AssistantChunk.Fallback;
            yield break;
        }

        using (response)
        {
            await using var body = await response.Content.ReadAsStreamAsync(CancellationToken.None);
            using var streamReader = new StreamReader(body);
            var reader = new ServerSentEventReader(streamReader);
            var textChunks = 0;

            while (true)
            {
                var token = textChunks == 0 ? firstChunkTimeout.Token : cancellationToken;
                var (evt, readFailure) = await ReadAsync(reader, token, cancellationToken);
                if (readFailure is not null)
                {
                    if (textChunks == 0)
                    {
                        logger.LogWarning("Asistan servisinden ilk parça gelmedi ({Reason}); yedek mesaj gönderildi.", readFailure);
                        yield return AssistantChunk.Fallback;
                    }
                    else
                    {
                        logger.LogWarning("Asistan yanıtı yarıda kesildi ({Reason}).", readFailure);
                        yield return AssistantChunk.Interrupted;
                    }

                    yield break;
                }

                if (evt is null || evt.Name == "done")
                {
                    if (textChunks == 0)
                    {
                        logger.LogWarning("Asistan servisi boş yanıt döndü; yedek mesaj gönderildi.");
                        yield return AssistantChunk.Fallback;
                    }

                    yield break;
                }

                if (evt.Name == "error")
                {
                    if (textChunks == 0)
                    {
                        logger.LogWarning("Asistan servisi ilk parçadan önce hata bildirdi; yedek mesaj gönderildi.");
                        yield return AssistantChunk.Fallback;
                    }
                    else
                    {
                        logger.LogWarning("Asistan servisi akış sırasında hata bildirdi.");
                        yield return AssistantChunk.Interrupted;
                    }

                    yield break;
                }

                if (evt.Name != ServerSentEvent.MessageEvent || evt.Data.Length == 0)
                {
                    continue;
                }

                if (textChunks == 0)
                {
                    // İlk parça geldi; zaman aşımı yalnızca ilk parça içindir.
                    firstChunkTimeout.CancelAfter(Timeout.InfiniteTimeSpan);
                }

                textChunks++;
                yield return AssistantChunk.FromText(evt.Data);
            }
        }
    }

    private async Task<(HttpResponseMessage? Response, string? Failure)> OpenAsync(
        string message,
        IReadOnlyList<ChatHistoryMessage> history,
        IReadOnlyList<FaqEntry> faqs,
        CancellationToken timeoutToken,
        CancellationToken requestToken)
    {
        var payload = new PythonChatRequest(
            message,
            history.Select(m => new PythonChatMessage(m.Role, Truncate(m.Content))).ToArray(),
            faqs.Select(f => new PythonFaq(f.Question, f.Answer, f.Category)).ToArray());

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat")
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };
        request.Headers.Accept.ParseAdd("text/event-stream");

        try
        {
            var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutToken);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                response.Dispose();
                return (null, $"HTTP {status}");
            }

            return (response, null);
        }
        catch (OperationCanceledException) when (!requestToken.IsCancellationRequested)
        {
            return (null, "zaman aşımı");
        }
        catch (HttpRequestException ex)
        {
            return (null, $"bağlantı hatası: {ex.HttpRequestError}");
        }
    }

    private static async Task<(ServerSentEvent? Event, string? Failure)> ReadAsync(
        ServerSentEventReader reader,
        CancellationToken readToken,
        CancellationToken requestToken)
    {
        try
        {
            return (await reader.ReadAsync(readToken), null);
        }
        catch (OperationCanceledException) when (!requestToken.IsCancellationRequested)
        {
            return (null, "zaman aşımı");
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            return (null, $"okuma hatası: {ex.GetType().Name}");
        }
    }

    private static string Truncate(string content) =>
        content.Length <= MaxContentLength ? content : content[..MaxContentLength];

    private sealed record PythonChatRequest(string Message, PythonChatMessage[] History, PythonFaq[] Faqs);

    private sealed record PythonChatMessage(string Role, string Content);

    private sealed record PythonFaq(string Question, string Answer, string? Category);
}
