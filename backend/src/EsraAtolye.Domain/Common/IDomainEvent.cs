namespace EsraAtolye.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
