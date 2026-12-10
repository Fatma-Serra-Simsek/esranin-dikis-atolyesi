using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

public interface IQuery<TResponse>
    where TResponse : Result;
