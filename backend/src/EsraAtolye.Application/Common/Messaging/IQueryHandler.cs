using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : Result
{
    Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken);
}
