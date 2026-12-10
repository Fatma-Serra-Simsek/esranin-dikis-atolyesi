using System.Collections.Concurrent;
using System.Reflection;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Infrastructure.Common.Persistence;

// AggregateRoot<TId> genel olduğundan olaylara tür başına önbelleğe alınmış reflection ile erişilir.
internal static class DomainEventAccessor
{
    private sealed record Accessor(PropertyInfo Events, MethodInfo Clear);

    private static readonly ConcurrentDictionary<Type, Accessor?> Cache = new();

    public static bool IsAggregateRoot(Type type) => Get(type) is not null;

    public static IReadOnlyCollection<IDomainEvent> GetEvents(object entity) =>
        Get(entity.GetType()) is { } accessor
            ? (IReadOnlyCollection<IDomainEvent>)accessor.Events.GetValue(entity)!
            : [];

    public static void Clear(object entity) => Get(entity.GetType())?.Clear.Invoke(entity, null);

    private static Accessor? Get(Type type) =>
        Cache.GetOrAdd(type, static t =>
        {
            for (var current = t; current is not null; current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(AggregateRoot<>))
                {
                    return new Accessor(
                        current.GetProperty(nameof(AggregateRoot<int>.DomainEvents))!,
                        current.GetMethod(nameof(AggregateRoot<int>.ClearDomainEvents))!);
                }
            }

            return null;
        });
}
