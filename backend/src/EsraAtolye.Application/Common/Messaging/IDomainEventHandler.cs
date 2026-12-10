using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
