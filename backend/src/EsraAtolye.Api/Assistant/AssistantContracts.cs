using EsraAtolye.Application.Assistant;

namespace EsraAtolye.Api.Assistant;

/// <summary>Sözleşme: ChatRequest.</summary>
public sealed record ChatRequest(string? Message, IReadOnlyList<ChatMessage>? History)
{
    public IReadOnlyList<ChatHistoryMessage>? ToHistory() =>
        History?.Select(m => new ChatHistoryMessage(m.Role ?? string.Empty, m.Content!)).ToArray();
}

/// <summary>Sözleşme: ChatMessage.</summary>
public sealed record ChatMessage(string? Role, string? Content);
