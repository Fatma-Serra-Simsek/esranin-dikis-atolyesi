using System.Collections.Concurrent;
using EsraAtolye.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.Application.Common.Messaging;

internal sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    // Reflection ile kurulan çağrılar tür başına bir kez oluşturulur.
    private static readonly ConcurrentDictionary<Type, object> CommandInvokers = new();
    private static readonly ConcurrentDictionary<Type, object> QueryInvokers = new();
    private static readonly ConcurrentDictionary<Type, EventInvoker> EventInvokers = new();

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
        where TResponse : Result
    {
        ArgumentNullException.ThrowIfNull(command);

        var invoker = (CommandInvoker<TResponse>)CommandInvokers.GetOrAdd(
            command.GetType(),
            static (type, _) => Activator.CreateInstance(
                typeof(CommandInvoker<,>).MakeGenericType(type, typeof(TResponse)))!,
            0);

        return invoker.Invoke(serviceProvider, command, cancellationToken);
    }

    public Task<TResponse> Query<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
        where TResponse : Result
    {
        ArgumentNullException.ThrowIfNull(query);

        var invoker = (QueryInvoker<TResponse>)QueryInvokers.GetOrAdd(
            query.GetType(),
            static (type, _) => Activator.CreateInstance(
                typeof(QueryInvoker<,>).MakeGenericType(type, typeof(TResponse)))!,
            0);

        return invoker.Invoke(serviceProvider, query, cancellationToken);
    }

    public async Task Publish(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var invoker = EventInvokers.GetOrAdd(
            domainEvent.GetType(),
            static type => (EventInvoker)Activator.CreateInstance(typeof(EventInvoker<>).MakeGenericType(type))!);

        await invoker.Invoke(serviceProvider, domainEvent, cancellationToken);
    }

    private abstract class CommandInvoker<TResponse>
        where TResponse : Result
    {
        public abstract Task<TResponse> Invoke(
            IServiceProvider provider, ICommand<TResponse> command, CancellationToken cancellationToken);
    }

    private sealed class CommandInvoker<TCommand, TResponse> : CommandInvoker<TResponse>
        where TCommand : ICommand<TResponse>
        where TResponse : Result
    {
        public override Task<TResponse> Invoke(
            IServiceProvider provider, ICommand<TResponse> command, CancellationToken cancellationToken)
        {
            var handler = provider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
            var decorated = new ValidationCommandHandlerDecorator<TCommand, TResponse>(
                handler,
                provider.GetServices<FluentValidation.IValidator<TCommand>>());
            return decorated.Handle((TCommand)command, cancellationToken);
        }
    }

    private abstract class QueryInvoker<TResponse>
        where TResponse : Result
    {
        public abstract Task<TResponse> Invoke(
            IServiceProvider provider, IQuery<TResponse> query, CancellationToken cancellationToken);
    }

    private sealed class QueryInvoker<TQuery, TResponse> : QueryInvoker<TResponse>
        where TQuery : IQuery<TResponse>
        where TResponse : Result
    {
        public override Task<TResponse> Invoke(
            IServiceProvider provider, IQuery<TResponse> query, CancellationToken cancellationToken)
        {
            var handler = provider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
            var decorated = new ValidationQueryHandlerDecorator<TQuery, TResponse>(
                handler,
                provider.GetServices<FluentValidation.IValidator<TQuery>>());
            return decorated.Handle((TQuery)query, cancellationToken);
        }
    }

    private abstract class EventInvoker
    {
        public abstract Task Invoke(IServiceProvider provider, IDomainEvent domainEvent, CancellationToken cancellationToken);
    }

    private sealed class EventInvoker<TEvent> : EventInvoker
        where TEvent : IDomainEvent
    {
        public override async Task Invoke(
            IServiceProvider provider, IDomainEvent domainEvent, CancellationToken cancellationToken)
        {
            foreach (var handler in provider.GetServices<IDomainEventHandler<TEvent>>())
            {
                await handler.Handle((TEvent)domainEvent, cancellationToken);
            }
        }
    }
}
