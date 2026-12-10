using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface ICommand<TResponse>
    where TResponse : Result;
