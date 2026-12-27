namespace EsraAtolye.Application.Assistant;

public enum AssistantChunkKind
{
    /// <summary>Asistanın yanıt parçası.</summary>
    Text,

    /// <summary>Servis kapalı ya da ilk parça zamanında gelmedi; tek bir yedek mesaj.</summary>
    Fallback,

    /// <summary>Yanıt akış sırasında yarıda kesildi.</summary>
    Error
}

public sealed record AssistantChunk(AssistantChunkKind Kind, string Text)
{
    public const string FallbackMessage =
        "Şu an sorunuza yanıt veremiyorum. Lütfen birkaç dakika sonra tekrar deneyin.";

    public static AssistantChunk FromText(string text) => new(AssistantChunkKind.Text, text);

    public static readonly AssistantChunk Fallback = new(AssistantChunkKind.Fallback, FallbackMessage);

    public static readonly AssistantChunk Interrupted = new(AssistantChunkKind.Error, string.Empty);
}

public sealed record ChatHistoryMessage(string Role, string Content)
{
    public const string UserRole = "user";
    public const string AssistantRole = "assistant";
}

/// <summary>
/// Asistan servisine giden port (Adapter deseni, FR-9.1). Uygulaması Python servisini çağırır;
/// servis kapalıysa ya da zamanında yanıt vermezse istisna atmaz, <see cref="AssistantChunk.Fallback"/> üretir.
/// </summary>
public interface IAssistantClient
{
    IAsyncEnumerable<AssistantChunk> StreamAsync(
        string message,
        IReadOnlyList<ChatHistoryMessage> history,
        IReadOnlyList<FaqEntry> faqs,
        CancellationToken cancellationToken = default);
}

/// <summary>Asistanın açık olup olmadığı. G9'a kadar Assistant:Enabled yapılandırmasından, sonra site_settings'ten.</summary>
public interface IAssistantSettings
{
    bool Enabled { get; }
}
