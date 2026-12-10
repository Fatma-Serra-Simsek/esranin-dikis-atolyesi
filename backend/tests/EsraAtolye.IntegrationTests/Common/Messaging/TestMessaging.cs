using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.IntegrationTests.Common.Messaging;

// Yalnızca testlerde kullanılan örnek komut, işleyici, doğrulayıcı ve olaylar.
public sealed record CreateThingCommand(string Name) : ICommand<Result<string>>;

public sealed class CreateThingCommandValidator : AbstractValidator<CreateThingCommand>
{
    public CreateThingCommandValidator() =>
        RuleFor(c => c.Name).NotEmpty().WithMessage("Ad boş olamaz.");
}

public sealed class CallTracker
{
    public List<string> Calls { get; } = [];
}

public sealed class CreateThingCommandHandler(CallTracker tracker) : ICommandHandler<CreateThingCommand, Result<string>>
{
    public Task<Result<string>> Handle(CreateThingCommand command, CancellationToken cancellationToken)
    {
        tracker.Calls.Add("handler");
        return Task.FromResult(Result.Success(command.Name));
    }
}

public sealed record ThingCreatedEvent(string Name) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed class FirstThingCreatedHandler(CallTracker tracker) : IDomainEventHandler<ThingCreatedEvent>
{
    public Task Handle(ThingCreatedEvent domainEvent, CancellationToken cancellationToken)
    {
        tracker.Calls.Add("first");
        return Task.CompletedTask;
    }
}

public sealed class SecondThingCreatedHandler(CallTracker tracker) : IDomainEventHandler<ThingCreatedEvent>
{
    public Task Handle(ThingCreatedEvent domainEvent, CancellationToken cancellationToken)
    {
        tracker.Calls.Add("second");
        return Task.CompletedTask;
    }
}
