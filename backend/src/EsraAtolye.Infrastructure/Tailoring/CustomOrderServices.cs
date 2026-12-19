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
