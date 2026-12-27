using System.Text;

namespace EsraAtolye.Infrastructure.Assistant;

/// <summary>Bir SSE olayı; olay adı yoksa <c>message</c>.</summary>
internal sealed record ServerSentEvent(string Name, string Data)
{
    public const string MessageEvent = "message";
}

/// <summary>Python servisinin text/event-stream yanıtını olaylara ayırır.</summary>
internal sealed class ServerSentEventReader(StreamReader reader)
{
    /// <summary>Sonraki olayı döner; akış bittiyse null.</summary>
    public async Task<ServerSentEvent?> ReadAsync(CancellationToken cancellationToken)
    {
        string? name = null;
        StringBuilder? data = null;

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                return data is null && name is null ? null : Build(name, data);
            }

            if (line.Length == 0)
            {
                if (data is null && name is null)
                {
                    continue;
                }

                return Build(name, data);
            }

            if (line.StartsWith(':'))
            {
                continue;
            }

            var colon = line.IndexOf(':');
            var field = colon < 0 ? line : line[..colon];
            var value = colon < 0 ? string.Empty : line[(colon + 1)..];
            if (value.StartsWith(' '))
            {
                value = value[1..];
            }

            if (field == "event")
            {
                name = value;
            }
            else if (field == "data")
            {
                data = data is null ? new StringBuilder(value) : data.Append('\n').Append(value);
            }
        }
    }

    private static ServerSentEvent Build(string? name, StringBuilder? data) =>
        new(string.IsNullOrEmpty(name) ? ServerSentEvent.MessageEvent : name, data?.ToString() ?? string.Empty);
}
