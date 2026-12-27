using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Ordering;

internal sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Order>()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> ListPendingByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Order>()
            .Where(o => o.UserId == userId && o.Status == OrderStatus.PendingPayment)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Order>> ListPaidByCustomOrderIdAsync(
        Guid customOrderId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Order>()
            .Where(o => o.PaidAt != null && o.Items.Any(i => i.CustomOrderId == customOrderId))
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(Order order) => dbContext.Set<Order>().Add(order);
}

internal sealed class OrderQueries(AppDbContext dbContext) : IOrderQueries
{
    public async Task<PagedResult<OrderSummaryDto>> ListPaidForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Order>()
            .AsNoTracking()
            .Where(o => o.UserId == userId && o.PaidAt != null);

        var totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = orders
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.OrderNo,
                o.Status,
                o.Total,
                o.Items.Sum(i => i.Quantity),
                o.Items.Select(i => i.ProductName).ToArray(),
                o.CreatedAt))
            .ToArray();

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, totalCount);
    }

    public async Task<OrderDetailDto?> GetDetailForUserAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Set<Order>()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);

        return order is null ? null : MapDetail(order);
    }

    public async Task<PagedResult<OrderDetailDto>> ListForWorkshopAsync(
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Order>()
            .AsNoTracking()
            .Where(o => o.PaidAt != null && o.Items.Any(i => i.Kind == OrderItemKind.Product));
        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderDetailDto>(orders.Select(MapDetail).ToArray(), page, pageSize, totalCount);
    }

    public Task<int> CountProductOrdersToPrepareAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<Order>()
            .AsNoTracking()
            .Where(o => o.PaidAt != null
                && (o.Status == OrderStatus.Paid || o.Status == OrderStatus.Preparing)
                && o.Items.Any(i => i.Kind == OrderItemKind.Product))
            .CountAsync(cancellationToken);

    internal static OrderDetailDto MapDetail(Order order) =>
        new(
            order.Id,
            order.OrderNo,
            order.UserId,
            order.Status,
            order.ShippingMode,
            order.Items
                .Select(i => new OrderItemDto(
                    i.Id,
                    i.Kind,
                    i.ProductVariantId,
                    i.CustomOrderId,
                    i.ProductName,
                    i.Size,
                    i.UnitPrice,
                    i.Quantity,
                    i.LineTotal))
                .ToArray(),
            order.Subtotal,
            order.ShippingFee,
            order.Total,
            order.ShippingAddress,
            order.TrackingNo,
            order.CreatedAt,
            order.PaidAt);
}

internal sealed class OrderNumberGenerator(AppDbContext dbContext, TimeProvider timeProvider) : IOrderNumberGenerator
{
    public async Task<string> NextAsync(CancellationToken cancellationToken = default)
    {
        var nextValue = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('ordering.order_no_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);

        var year = timeProvider.GetUtcNow().Year;
        return $"ES-{year:D4}-{nextValue:D6}";
    }
}

internal sealed class OrderReader(AppDbContext dbContext) : IOrderReader
{
    public async Task<OrderDetailDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Set<Order>()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        return order is null ? null : OrderQueries.MapDetail(order);
    }

    public async Task<IReadOnlyList<OrderDetailDto>> ListPaidByCustomOrderIdAsync(
        Guid customOrderId,
        CancellationToken cancellationToken = default)
    {
        var orders = await dbContext.Set<Order>()
            .AsNoTracking()
            .Where(o => o.PaidAt != null && o.Items.Any(i => i.CustomOrderId == customOrderId))
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
        return orders.Select(OrderQueries.MapDetail).ToArray();
    }
}
