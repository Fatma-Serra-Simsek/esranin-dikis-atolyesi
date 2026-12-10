using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface ICommandHandler<in TCommand, TResponse>
    where TCommand : ICommand<TResponse>
    where TResponse : Result
{
    Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken);
}
