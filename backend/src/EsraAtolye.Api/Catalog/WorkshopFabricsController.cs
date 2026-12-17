using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog.Workshop;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/workshop/fabrics")]
[Tags("Catalog")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopFabricsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listWorkshopFabrics")]
    [ProducesResponseType<WorkshopFabricPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListFabrics(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(
            new ListWorkshopFabricsQuery(search, isActive, page, pageSize),
            cancellationToken);

        return result.ToActionResult(dto => Ok(WorkshopFabricPageResponse.FromDto(dto)));
    }

    [HttpPost]
    [EndpointName("createWorkshopFabric")]
    [ProducesResponseType<WorkshopFabricResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateFabric(
        [FromBody] FabricUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateWorkshopFabricCommand(
            request.Name,
            request.Type,
            request.Color,
            request.Composition,
            request.StretchLevel,
            request.ThicknessLevel,
            request.CareInstructions,
            request.PricePerMeter,
            request.StockMeters,
            request.ImageUrls ?? []);

        var result = await dispatcher.Send(command, cancellationToken);
        return result.ToActionResult(dto =>
            StatusCode(StatusCodes.Status201Created, WorkshopFabricResponse.FromDto(dto)));
    }

    [HttpPut("{id:guid}")]
    [EndpointName("updateWorkshopFabric")]
    [ProducesResponseType<WorkshopFabricResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFabric(
        Guid id,
        [FromBody] FabricUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateWorkshopFabricCommand(
            id,
            request.Name,
            request.Type,
            request.Color,
            request.Composition,
            request.StretchLevel,
            request.ThicknessLevel,
            request.CareInstructions,
            request.PricePerMeter,
            request.StockMeters,
            request.ImageUrls ?? []);

        var result = await dispatcher.Send(command, cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopFabricResponse.FromDto(dto)));
    }

    [HttpPatch("{id:guid}/status")]
    [EndpointName("setWorkshopFabricStatus")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetFabricStatus(
        Guid id,
        [FromBody] ActiveStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new SetWorkshopFabricStatusCommand(id, request.IsActive),
            cancellationToken);

        return result.ToActionResult();
    }
}
