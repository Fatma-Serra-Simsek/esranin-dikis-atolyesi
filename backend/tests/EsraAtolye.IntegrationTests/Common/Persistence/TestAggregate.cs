using EsraAtolye.Domain.Common;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.IntegrationTests.Common.Persistence;

// Yalnızca testte kullanılan varlık, olay ve DbContext.
public sealed record ThingSavedEvent(Guid ThingId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed class TestAggregate : AggregateRoot<Guid>
{
    private TestAggregate()
    {
    }

    public TestAggregate(Guid id) : base(id) => RaiseDomainEvent(new ThingSavedEvent(id));
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : AppDbContext(options)
{
    public DbSet<TestAggregate> Things => Set<TestAggregate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestAggregate>(b =>
        {
            b.ToTable("things", "test");
            b.HasKey(t => t.Id);
            b.Property(t => t.Id).ValueGeneratedNever();
        });

        base.OnModelCreating(modelBuilder);
    }
}
