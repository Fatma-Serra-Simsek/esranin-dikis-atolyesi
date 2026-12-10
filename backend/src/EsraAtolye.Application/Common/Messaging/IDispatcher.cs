using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface IDispatcher
{
    Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
        where TResponse : Result;

    Task<TResponse> Query<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
        where TResponse : Result;

    Task Publish(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
