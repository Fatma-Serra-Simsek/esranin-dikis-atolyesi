using EsraAtolye.Application.Tailoring.Templates;
using EsraAtolye.Domain.Tailoring;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EsraAtolye.Infrastructure.Tailoring;

/// <summary>
/// Şablon uçlarının okuma sorguları. İki uç da bellek içi önbellekten döner (NFR-08); şablon verisi yalnızca
/// seed ile değiştiği için önbellek süresizdir. Bulunamayan şablon önbelleğe alınmaz.
/// </summary>
internal sealed class TemplateQueries(AppDbContext dbContext, IMemoryCache memoryCache) : ITemplateQueries
{
    private const string ListKey = "tailoring:templates";

    public async Task<IReadOnlyList<GarmentTemplateDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue(ListKey, out IReadOnlyList<GarmentTemplateDto>? cached) && cached is not null)
        {
            return cached;
        }

        var templates = await dbContext.Set<GarmentTemplate>()
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Select(t => new GarmentTemplateDto(t.Id, t.Code, t.Name))
            .ToListAsync(cancellationToken);

        IReadOnlyList<GarmentTemplateDto> result = templates
            .OrderBy(t => TemplateOrdering.IndexOf(t.Code))
            .ToArray();

        memoryCache.Set(ListKey, result);
        return result;
    }

    public async Task<TemplateOptionsDto?> GetOptionsAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        var key = $"tailoring:template-options:{templateId:N}";
        if (memoryCache.TryGetValue(key, out TemplateOptionsDto? cached) && cached is not null)
        {
            return cached;
        }

        var template = await dbContext.Set<GarmentTemplate>()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == templateId, cancellationToken);

        if (template is null)
        {
            return null;
        }

        var result = TemplateOrdering.ToOptionsDto(template);
        memoryCache.Set(key, result);
        return result;
    }
}
