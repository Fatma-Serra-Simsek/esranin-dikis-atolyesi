using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Common;

public sealed class AggregateRootTests
{
    private sealed record SampleDomainEvent(Guid AggregateId, DateTimeOffset OccurredAt) : IDomainEvent;

    private sealed class SampleAggregate : AggregateRoot<Guid>
    {
        public SampleAggregate(Guid id) : base(id)
        {
        }

        public void TriggerEvent(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
    }

    [Fact]
    public void RaiseDomainEvent_adds_events_in_order()
    {
        var aggregate = new SampleAggregate(Guid.NewGuid());
        var first = new SampleDomainEvent(aggregate.Id, DateTimeOffset.UtcNow);
        var second = new SampleDomainEvent(aggregate.Id, DateTimeOffset.UtcNow.AddSeconds(1));

        aggregate.TriggerEvent(first);
        aggregate.TriggerEvent(second);

        Assert.Equal(2, aggregate.DomainEvents.Count);
        Assert.Equal([first, second], aggregate.DomainEvents);
    }

    [Fact]
    public void ClearDomainEvents_removes_all_raised_events()
    {
        var aggregate = new SampleAggregate(Guid.NewGuid());
        aggregate.TriggerEvent(new SampleDomainEvent(aggregate.Id, DateTimeOffset.UtcNow));

        aggregate.ClearDomainEvents();

        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public void RaiseDomainEvent_throws_when_event_is_null()
    {
        var aggregate = new SampleAggregate(Guid.NewGuid());

        Assert.Throws<ArgumentNullException>(() => aggregate.TriggerEvent(null!));
    }

    [Fact]
    public void AggregateRoot_inherits_entity_id_equality()
    {
        var id = Guid.NewGuid();
        var left = new SampleAggregate(id);
        var right = new SampleAggregate(id);

        Assert.Equal(left, right);
        Assert.True(left == right);
    }
}
