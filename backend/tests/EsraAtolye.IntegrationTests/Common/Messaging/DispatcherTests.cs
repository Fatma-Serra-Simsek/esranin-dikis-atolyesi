using EsraAtolye.Application;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Common.Messaging;

public sealed class DispatcherTests
{
    private static (ServiceProvider Provider, CallTracker Tracker) CreateProvider()
    {
        var tracker = new CallTracker();
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddHandlersFromAssembly(typeof(DispatcherTests).Assembly);
        services.AddScoped<FluentValidation.IValidator<CreateThingCommand>, CreateThingCommandValidator>();
        services.AddSingleton(tracker);
        return (services.BuildServiceProvider(), tracker);
    }

    [Fact]
    public async Task Send_calls_handler_when_command_is_valid()
    {
        var (provider, tracker) = CreateProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

        var result = await dispatcher.Send(new CreateThingCommand("kumaş"));

        Assert.True(result.IsSuccess);
        Assert.Equal("kumaş", result.Value);
        Assert.Equal(["handler"], tracker.Calls);
    }

    [Fact]
    public async Task Send_returns_validation_error_and_skips_handler_when_command_is_invalid()
    {
        var (provider, tracker) = CreateProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

        var result = await dispatcher.Send(new CreateThingCommand(""));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["Ad boş olamaz."], error.Errors["Name"]);
        Assert.Empty(tracker.Calls);
    }

    [Fact]
    public async Task Publish_calls_all_handlers_of_the_event_in_order()
    {
        var (provider, tracker) = CreateProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

        await dispatcher.Publish(new ThingCreatedEvent("x"));

        Assert.Equal(2, tracker.Calls.Count);
        Assert.Contains("first", tracker.Calls);
        Assert.Contains("second", tracker.Calls);
    }
}
