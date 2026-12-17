using System.Globalization;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Catalog;

internal sealed class FabricQueries(AppDbContext dbContext) : IFabricQueries
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<PagedResult<FabricSummaryDto>> ListFabricsAsync(
        ListFabricsFilter filter,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Fabric> query = dbContext.Set<Fabric>()
            .AsNoTracking()
            .Where(f => f.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            var typeLower = filter.Type.Trim().ToLower(TurkishCulture);
            // lower(type) ifadesi CatalogIndexes ifade indeksiyle eşleşir.
            query = query.Where(f => f.Type.ToLower() == typeLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Color))
        {
            var colorLower = filter.Color.Trim().ToLower(TurkishCulture);
            query = query.Where(f => f.Color.ToLower() == colorLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Composition))
        {
            // ILIKE "ı" ile "I", "i" ile "İ" harflerini eşleştirmeyebilir; iki tarafta da hepsi "i" sayılır.
            var escaped = EscapeLike(filter.Composition.Trim().Replace('ı', 'i').Replace('İ', 'i'));
            var pattern = $"%{escaped}%";
            query = query.Where(f => EF.Functions.ILike(
                f.Composition.Replace("ı", "i").Replace("İ", "i"), pattern, "\\"));
        }

        if (filter.MinPrice.HasValue)
        {
            var minPrice = filter.MinPrice.Value;
            query = query.Where(f => f.PricePerMeter >= minPrice);
        }

        if (filter.MaxPrice.HasValue)
        {
            var maxPrice = filter.MaxPrice.Value;
            query = query.Where(f => f.PricePerMeter <= maxPrice);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(f => f.Name)
            .ThenBy(f => f.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(f => new FabricSummaryDto(
                f.Id,
                f.Name,
                f.Type,
                f.Color,
                f.Composition,
                f.StretchLevel.ToString(),
                f.ThicknessLevel.ToString(),
                f.PricePerMeter,
                f.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Url)
                    .FirstOrDefault(),
                f.StockMeters > 0))
            .ToListAsync(cancellationToken);

        return new PagedResult<FabricSummaryDto>(items, filter.Page, filter.PageSize, totalCount);
    }

    public async Task<FabricDetailDto?> GetFabricAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Fabric>()
            .AsNoTracking()
            .Where(f => f.Id == id && f.IsActive)
            .Select(f => new FabricDetailDto(
                f.Id,
                f.Name,
                f.Type,
                f.Color,
                f.Composition,
                f.StretchLevel.ToString(),
                f.ThicknessLevel.ToString(),
                f.PricePerMeter,
                f.CareInstructions,
                f.StockMeters,
                f.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new FabricImageDto(i.Id, i.Url, i.SortOrder))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<WorkshopFabricDto>> ListWorkshopFabricsAsync(
        ListWorkshopFabricsFilter filter,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Fabric> query = dbContext.Set<Fabric>().AsNoTracking();

        if (filter.IsActive.HasValue)
        {
            var isActive = filter.IsActive.Value;
            query = query.Where(f => f.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var escaped = EscapeLike(filter.Search.Trim().Replace('ı', 'i').Replace('İ', 'i'));
            var pattern = $"%{escaped}%";
            query = query.Where(f => EF.Functions.ILike(
                f.Name.Replace("ı", "i").Replace("İ", "i"), pattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(f => f.Name)
            .ThenBy(f => f.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(f => new WorkshopFabricDto(
                f.Id,
                f.Name,
                f.Type,
                f.Color,
                f.Composition,
                f.StretchLevel.ToString(),
                f.ThicknessLevel.ToString(),
                f.PricePerMeter,
                f.CareInstructions,
                f.StockMeters,
                f.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new FabricImageDto(i.Id, i.Url, i.SortOrder))
                    .ToList(),
                f.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkshopFabricDto>(items, filter.Page, filter.PageSize, totalCount);
    }

    private static string EscapeLike(string input) =>
        input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
