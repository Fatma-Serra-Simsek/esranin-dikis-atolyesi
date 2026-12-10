using EsraAtolye.Domain.Common;
using EsraAtolye.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Common.Persistence;

public class AppDbContext(DbContextOptions options) : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Domain olayları bellekte tutulur, veritabanına yazılmaz.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entityType.ClrType.GetProperty(nameof(AggregateRoot<int>.DomainEvents)) is not null
                && DomainEventAccessor.IsAggregateRoot(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).Ignore(nameof(AggregateRoot<int>.DomainEvents));
            }
        }
    }
}
