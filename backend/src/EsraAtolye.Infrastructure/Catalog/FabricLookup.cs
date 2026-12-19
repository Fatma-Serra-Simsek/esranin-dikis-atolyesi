using EsraAtolye.Application.Catalog;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

/// <summary>IFabricLookup'ın Catalog tarafındaki uygulaması; Tailoring kumaş tablosuna dokunmaz.</summary>
internal sealed class FabricLookup(AppDbContext dbContext) : IFabricLookup
{
    public async Task<FabricSnapshot?> GetAsync(Guid fabricId, CancellationToken cancellationToken = default)
    {
        var result = await GetByIdsAsync([fabricId], cancellationToken);
        return result.GetValueOrDefault(fabricId);
    }

    public async Task<IReadOnlyDictionary<Guid, FabricSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<Guid> fabricIds,
        CancellationToken cancellationToken = default)
    {
        if (fabricIds.Count == 0)
        {
            return new Dictionary<Guid, FabricSnapshot>();
        }

        var ids = fabricIds.Distinct().ToArray();
        var rows = await dbContext.Set<Fabric>()
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(f => ids.Contains(f.Id))
            .Select(f => new
            {
                f.Id,
                f.Name,
                ImageUrl = dbContext.Set<FabricImage>()
                    .Where(i => i.FabricId == f.Id)
                    .OrderBy(i => i.SortOrder)
                    .Select(i => i.Url)
                    .FirstOrDefault(),
                f.IsActive,
                f.StockMeters
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            r => r.Id,
            r => new FabricSnapshot(r.Id, r.Name, r.ImageUrl, r.IsActive, r.StockMeters > 0));
    }
}
