using EsraAtolye.Application;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Infrastructure;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EsraAtolye.IntegrationTests.Common.Persistence;

public sealed class ThingSavedTracker
{
    public List<Guid> Seen { get; } = [];
}

public sealed class ThingSavedHandler(ThingSavedTracker tracker) : IDomainEventHandler<ThingSavedEvent>
{
    public Task Handle(ThingSavedEvent domainEvent, CancellationToken cancellationToken)
    {
        tracker.Seen.Add(domainEvent.ThingId);
        return Task.CompletedTask;
    }
}

// esra_atolye_test migration'larla kurulduğundan, EnsureCreated için ayrı geçici bir veritabanı kullanılır.
public sealed class EventsDatabaseFixture : IAsyncLifetime
{
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException("ConnectionStrings__Default ortam değişkeni tanımlı olmalı.");
        var builder = new NpgsqlConnectionStringBuilder(baseConnection);
        builder.Database += "_events";
        ConnectionString = builder.ConnectionString;

        await using var context = CreateContext(ConnectionString);
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await using var context = CreateContext(ConnectionString);
        await context.Database.EnsureDeletedAsync();
    }

    private static TestDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<TestDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options);
}

public sealed class UnitOfWorkEventTests(EventsDatabaseFixture fixture) : IClassFixture<EventsDatabaseFixture>
{
    private ServiceProvider BuildProvider(ThingSavedTracker tracker)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = fixture.ConnectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddHandlersFromAssembly(typeof(UnitOfWorkEventTests).Assembly);
        services.AddInfrastructure(configuration);
        services.AddDbContext<TestDbContext>(o => o.UseNpgsql(fixture.ConnectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<AppDbContext>(sp => sp.GetRequiredService<TestDbContext>());
        services.AddSingleton(tracker);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task SaveChanges_publishes_aggregate_events_after_successful_save()
    {
        var tracker = new ThingSavedTracker();
        await using var provider = BuildProvider(tracker);
        await using var scope = provider.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<TestAggregate, Guid>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var aggregate = new TestAggregate(Guid.NewGuid());

        repository.Add(aggregate);
        Assert.Empty(tracker.Seen);
        await unitOfWork.SaveChangesAsync();

        Assert.Equal([aggregate.Id], tracker.Seen);
        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public async Task SaveChanges_does_not_publish_events_when_save_fails()
    {
        var tracker = new ThingSavedTracker();
        await using var provider = BuildProvider(tracker);
        var id = Guid.NewGuid();

        await using (var first = provider.CreateAsyncScope())
        {
            first.ServiceProvider.GetRequiredService<IRepository<TestAggregate, Guid>>().Add(new TestAggregate(id));
            await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        tracker.Seen.Clear();

        await using var second = provider.CreateAsyncScope();
        second.ServiceProvider.GetRequiredService<IRepository<TestAggregate, Guid>>().Add(new TestAggregate(id));
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());

        Assert.Empty(tracker.Seen);
    }
}
