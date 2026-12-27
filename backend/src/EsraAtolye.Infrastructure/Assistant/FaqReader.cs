using EsraAtolye.Application.Assistant;
using EsraAtolye.Domain.Assistant;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EsraAtolye.Infrastructure.Assistant;

/// <summary>Etkin SSS kayıtları; kategori ve soruya göre sıralı, 5 dakika bellek önbelleğinde (g8-02).</summary>
internal sealed class FaqReader(AppDbContext dbContext, IMemoryCache cache) : IFaqReader
{
    internal const string CacheKey = "assistant:faqs:active";
    internal static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<FaqEntry>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out IReadOnlyList<FaqEntry>? cached) && cached is not null)
        {
            return cached;
        }

        var faqs = await dbContext.Set<AssistantFaq>()
            .AsNoTracking()
            .Where(f => f.IsActive)
            .OrderBy(f => f.Category)
            .ThenBy(f => f.Question)
            .ThenBy(f => f.Id)
            .Select(f => new FaqEntry(f.Question, f.Answer, f.Category))
            .ToListAsync(cancellationToken);

        cache.Set(CacheKey, (IReadOnlyList<FaqEntry>)faqs, CacheDuration);
        return faqs;
    }

    public void InvalidateCache() => cache.Remove(CacheKey);
}
