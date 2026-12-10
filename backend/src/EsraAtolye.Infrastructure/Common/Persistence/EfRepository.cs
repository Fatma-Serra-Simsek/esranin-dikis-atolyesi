using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Common.Persistence;

internal sealed class EfRepository<T, TId>(AppDbContext dbContext) : IRepository<T, TId>
    where T : AggregateRoot<TId>
    where TId : notnull
{
    public async Task<T?> GetByIdAsync(TId id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<T>().FindAsync([id], cancellationToken);

    public void Add(T aggregate) => dbContext.Set<T>().Add(aggregate);

    public void Remove(T aggregate) => dbContext.Set<T>().Remove(aggregate);
}
