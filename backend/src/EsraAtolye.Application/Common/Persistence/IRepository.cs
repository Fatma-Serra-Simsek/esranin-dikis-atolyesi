using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Persistence;

public interface IRepository<T, in TId>
    where T : AggregateRoot<TId>
    where TId : notnull
{
    Task<T?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    void Add(T aggregate);

    void Remove(T aggregate);
}
