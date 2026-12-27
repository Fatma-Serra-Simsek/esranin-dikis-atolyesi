using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Tailoring;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Tailoring;

internal sealed class GarmentTemplateRepository(AppDbContext dbContext) : IGarmentTemplateRepository
{
    public async Task<GarmentTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<GarmentTemplate>()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
}

internal sealed class CustomDesignRepository(AppDbContext dbContext) : ICustomDesignRepository
{
    public void Add(CustomDesign design) => dbContext.Set<CustomDesign>().Add(design);
}

internal sealed class CustomOrderRepository(AppDbContext dbContext) : ICustomOrderRepository
{
    public void Add(CustomOrder order) => dbContext.Set<CustomOrder>().Add(order);

    public async Task<CustomOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<CustomOrder>().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
}

internal sealed class CustomOrderQueries(AppDbContext dbContext) : ICustomOrderQueries
{
    public async Task<PagedResult<CustomOrderListRow>> ListForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<CustomOrder>()
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(o => o.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await (
            from order in query
            join design in dbContext.Set<CustomDesign>().AsNoTracking().IgnoreAutoIncludes() on order.DesignId equals design.Id
            join template in dbContext.Set<GarmentTemplate>().AsNoTracking().IgnoreAutoIncludes() on design.TemplateId equals template.Id
            orderby order.CreatedAt descending, order.Id descending
            select new CustomOrderListRow(
                order.Id,
                order.OrderNo,
                order.Status,
                template.Name,
                design.FabricId,
                dbContext.Set<Quote>()
                    .Where(q => q.CustomOrderId == order.Id)
                    .OrderByDescending(q => q.CreatedAt)
                    .Select(q => (decimal?)q.Price)
                    .FirstOrDefault(),
                order.CreatedAt))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomOrderListRow>(rows, page, pageSize, totalCount);
    }

    public async Task<CustomOrderDetailData?> GetDetailForUserAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Set<CustomOrder>()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var design = await dbContext.Set<CustomDesign>()
            .AsNoTracking()
            .FirstAsync(d => d.Id == order.DesignId, cancellationToken);
        var template = await dbContext.Set<GarmentTemplate>()
            .AsNoTracking()
            .FirstAsync(t => t.Id == design.TemplateId, cancellationToken);

        return new CustomOrderDetailData(order, design, template);
    }

    public async Task<PagedResult<WorkshopCustomOrderListRow>> ListForWorkshopAsync(
        IReadOnlyCollection<CustomOrderStatus> statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<CustomOrder>()
            .AsNoTracking()
            .IgnoreAutoIncludes();
        if (statuses.Count > 0)
        {
            var statusList = statuses.ToList();
            query = query.Where(o => statusList.Contains(o.Status));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Yalnızca AwaitingQuote istenirse en eski üstte (24 saat hedefi); diğer durumda en yeni üstte (G7 ortak kararları).
        var oldestFirst = statuses.Count == 1 && statuses.Contains(CustomOrderStatus.AwaitingQuote);
        var ordered = oldestFirst
            ? query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id)
            : query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id);

        var rows = await (
            from order in ordered.Skip((page - 1) * pageSize).Take(pageSize)
            join design in dbContext.Set<CustomDesign>().AsNoTracking().IgnoreAutoIncludes() on order.DesignId equals design.Id
            join template in dbContext.Set<GarmentTemplate>().AsNoTracking().IgnoreAutoIncludes() on design.TemplateId equals template.Id
            select new
            {
                order.Id,
                order.OrderNo,
                order.UserId,
                order.Status,
                TemplateName = template.Name,
                design.FabricId,
                LatestQuotePrice = dbContext.Set<Quote>()
                    .Where(q => q.CustomOrderId == order.Id)
                    .OrderByDescending(q => q.CreatedAt)
                    .Select(q => (decimal?)q.Price)
                    .FirstOrDefault(),
                order.TrackingNo,
                order.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var items = (oldestFirst
                ? rows.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
                : rows.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id))
            .Select(r => new WorkshopCustomOrderListRow(
                r.Id, r.OrderNo, r.UserId, r.Status, r.TemplateName, r.FabricId, r.LatestQuotePrice, r.TrackingNo, r.CreatedAt))
            .ToArray();

        return new PagedResult<WorkshopCustomOrderListRow>(items, page, pageSize, totalCount);
    }

    public async Task<CustomOrderDetailData?> GetDetailAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Set<CustomOrder>()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var design = await dbContext.Set<CustomDesign>()
            .AsNoTracking()
            .FirstAsync(d => d.Id == order.DesignId, cancellationToken);
        var template = await dbContext.Set<GarmentTemplate>()
            .AsNoTracking()
            .FirstAsync(t => t.Id == design.TemplateId, cancellationToken);

        return new CustomOrderDetailData(order, design, template);
    }

    public async Task<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>> GetCartInfoAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default)
    {
        var ids = orderIds.Distinct().ToArray();
        var rows = await (
            from order in dbContext.Set<CustomOrder>().AsNoTracking().IgnoreAutoIncludes()
            where ids.Contains(order.Id)
            join design in dbContext.Set<CustomDesign>().AsNoTracking().IgnoreAutoIncludes() on order.DesignId equals design.Id
            join template in dbContext.Set<GarmentTemplate>().AsNoTracking().IgnoreAutoIncludes() on design.TemplateId equals template.Id
            select new
            {
                order.Id,
                order.OrderNo,
                order.UserId,
                order.Status,
                Latest = dbContext.Set<Quote>()
                    .Where(q => q.CustomOrderId == order.Id)
                    .OrderByDescending(q => q.CreatedAt)
                    .Select(q => new { q.Price, q.DeliveryDays })
                    .FirstOrDefault(),
                TemplateName = template.Name,
                order.TrackingNo
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            r => r.Id,
            r => new CustomOrderCartInfoDto(
                r.Id,
                r.OrderNo,
                r.UserId,
                r.Status,
                r.Latest?.Price,
                r.Latest?.DeliveryDays,
                r.TemplateName,
                r.TrackingNo));
    }
}

internal sealed class ConfigurationQuoteSettings(Microsoft.Extensions.Options.IOptions<QuoteOptions> options) : IQuoteSettings
{
    public int ValidityDays => options.Value.QuoteValidityDays;
}

/// <summary>Tailoring:QuoteValidityDays (varsayılan 3; açılışta 1–30 arası doğrulanır). G9'da site ayarlarına taşınır.</summary>
public sealed class QuoteOptions
{
    public const string SectionName = "Tailoring";

    public int QuoteValidityDays { get; set; } = 3;
}

internal sealed class CustomOrderNumberGenerator(AppDbContext dbContext, TimeProvider timeProvider) : ICustomOrderNumberGenerator
{
    public async Task<string> NextAsync(CancellationToken cancellationToken = default)
    {
        var nextValue = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('tailoring.custom_order_no_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);

        var year = timeProvider.GetUtcNow().Year;
        return $"OZ-{year:D4}-{nextValue:D6}";
    }
}

/// <summary>Panel özeti için özel sipariş sayıları (g7-11).</summary>
internal sealed class CustomOrderCounts(AppDbContext dbContext) : ICustomOrderCounts
{
    private static readonly CustomOrderStatus[] InProduction =
        [CustomOrderStatus.Paid, CustomOrderStatus.Cutting, CustomOrderStatus.Sewing];

    public async Task<CustomOrderCountsDto> GetWorkshopCountsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await dbContext.Set<CustomOrder>()
            .AsNoTracking()
            .Where(o => o.Status == CustomOrderStatus.AwaitingQuote || InProduction.Contains(o.Status))
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var awaitingQuote = counts.Where(c => c.Status == CustomOrderStatus.AwaitingQuote).Sum(c => c.Count);
        var inProduction = counts.Where(c => c.Status != CustomOrderStatus.AwaitingQuote).Sum(c => c.Count);
        return new CustomOrderCountsDto(awaitingQuote, inProduction);
    }
}
