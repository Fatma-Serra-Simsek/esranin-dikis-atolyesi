using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Common.Messaging;

internal sealed class ValidationCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
    {
        var failure = await ValidationRunner.ValidateAsync<TCommand, TResponse>(validators, command, cancellationToken);
        return failure ?? await inner.Handle(command, cancellationToken);
    }
}

internal sealed class ValidationQueryHandlerDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
    {
        var failure = await ValidationRunner.ValidateAsync<TQuery, TResponse>(validators, query, cancellationToken);
        return failure ?? await inner.Handle(query, cancellationToken);
    }
}

internal static class ValidationRunner
{
    public static async Task<TResponse?> ValidateAsync<TRequest, TResponse>(
        IEnumerable<IValidator<TRequest>> validators,
        TRequest request,
        CancellationToken cancellationToken)
        where TResponse : Result
    {
        var validatorList = validators as IReadOnlyCollection<IValidator<TRequest>> ?? validators.ToList();
        if (validatorList.Count == 0)
        {
            return null;
        }

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct().ToArray());

        return errors.Count == 0
            ? null
            : FailureFactory<TResponse>.Create(new ValidationError(errors));
    }
}

internal static class FailureFactory<TResponse>
    where TResponse : Result
{
    private static readonly Func<Error, TResponse> Factory = Build();

    public static TResponse Create(Error error) => Factory(error);

    private static Func<Error, TResponse> Build()
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return error => (TResponse)Result.Failure(error);
        }

        if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = typeof(TResponse).GetGenericArguments()[0];
            var method = typeof(Result)
                .GetMethods()
                .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition)
                .MakeGenericMethod(valueType);
            return (Func<Error, TResponse>)Delegate.CreateDelegate(typeof(Func<Error, TResponse>), method);
        }

        throw new InvalidOperationException(
            $"{typeof(TResponse).Name} yalnızca Result veya Result<T> olabilir.");
    }
}
