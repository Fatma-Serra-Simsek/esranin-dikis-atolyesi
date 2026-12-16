using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Common.Messaging;

[ApiController]
[Route("test-things")]
public sealed class TestThingsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateThingCommand command, CancellationToken ct) =>
        (await dispatcher.Send(command, ct)).ToActionResult();
}

public sealed class ValidationProblemTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Invalid_command_returns_400_problem_details_with_turkish_errors()
    {
        using var client = factory.WithWebHostBuilder(builder =>
        {
            builder.DisableCatalogSeed();
            builder.ConfigureServices(services =>
            {
                services.AddControllers().AddApplicationPart(typeof(TestThingsController).Assembly);
                services.AddHandlersFromAssemblyForTests();
            });
        }).CreateClient();

        using var response = await client.PostAsJsonAsync("/test-things", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        var errors = json.RootElement.GetProperty("errors");
        Assert.Equal("Ad boş olamaz.", errors.GetProperty("name")[0].GetString());
    }
}

internal static class TestServiceCollectionExtensions
{
    public static IServiceCollection AddHandlersFromAssemblyForTests(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateThingCommand, EsraAtolye.Domain.Common.Result<string>>, CreateThingCommandHandler>();
        services.AddScoped<FluentValidation.IValidator<CreateThingCommand>, CreateThingCommandValidator>();
        services.AddSingleton<CallTracker>();
        return services;
    }
}
