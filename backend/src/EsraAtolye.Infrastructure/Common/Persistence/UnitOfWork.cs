using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Common.Persistence;

internal sealed class UnitOfWork(AppDbContext dbContext, IDispatcher dispatcher) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Silinen aggregate'ler kayıttan sonra izlemeden çıkabileceği için olaylar kayıttan önce toplanır.
        var aggregates = dbContext.ChangeTracker.Entries()
            .Select(e => e.Entity)
            .Where(e => DomainEventAccessor.IsAggregateRoot(e.GetType()))
            .ToList();

        int result;
        try
        {
            result = await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("Eşzamanlı güncelleme çakışması oluştu.", ex);
        }

        // Kayıt başarısız olursa buraya gelinmez; olaylar yayınlanmaz ve temizlenmez.
        var domainEvents = aggregates.SelectMany(DomainEventAccessor.GetEvents).ToList();
        aggregates.ForEach(DomainEventAccessor.Clear);

        foreach (var domainEvent in domainEvents)
        {
            await dispatcher.Publish(domainEvent, cancellationToken);
        }

        return result;
    }

    public void ClearTracker() => dbContext.ChangeTracker.Clear();
}
