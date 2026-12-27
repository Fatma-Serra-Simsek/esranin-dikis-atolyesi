namespace EsraAtolye.Application.Assistant;

/// <summary>Asistana gönderilecek SSS kaydı.</summary>
public sealed record FaqEntry(string Question, string Answer, string? Category);

/// <summary>
/// Etkin SSS kayıtlarını okur (g8-02). Sonuç kısa süre önbellekte tutulur;
/// G9'daki SSS yönetimi (g9-05) değişiklikten sonra <see cref="InvalidateCache"/> çağırır.
/// </summary>
public interface IFaqReader
{
    Task<IReadOnlyList<FaqEntry>> GetActiveAsync(CancellationToken cancellationToken = default);

    void InvalidateCache();
}
