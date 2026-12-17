using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog.Workshop;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/workshop/products")]
[Tags("Catalog")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopProductsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listWorkshopProducts")]
    [ProducesResponseType<WorkshopProductPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListProducts(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(
            new ListWorkshopProductsQuery(search, isActive, page, pageSize),
            cancellationToken);

        return result.ToActionResult(dto => Ok(WorkshopProductPageResponse.FromDto(dto)));
    }

    [HttpPost]
    [EndpointName("createWorkshopProduct")]
    [ProducesResponseType<WorkshopProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateProduct(
        [FromBody] ProductUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateWorkshopProductCommand(
            request.CategoryId,
            request.Name,
            request.Slug,
            request.Description,
            request.Price,
            request.GarmentTemplateId,
            request.Variants?.Select(v => new ProductVariantInput(v.Size, v.StockQuantity)).ToList() ?? [],
            request.ImageUrls ?? []);

        var result = await dispatcher.Send(command, cancellationToken);
        return result.ToActionResult(dto =>
            StatusCode(StatusCodes.Status201Created, WorkshopProductResponse.FromDto(dto)));
    }

    [HttpPut("{id:guid}")]
    [EndpointName("updateWorkshopProduct")]
    [ProducesResponseType<WorkshopProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProduct(
        Guid id,
        [FromBody] ProductUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateWorkshopProductCommand(
            id,
            request.CategoryId,
            request.Name,
            request.Slug,
            request.Description,
            request.Price,
            request.GarmentTemplateId,
            request.Variants?.Select(v => new ProductVariantInput(v.Size, v.StockQuantity)).ToList() ?? [],
            request.ImageUrls ?? []);

        var result = await dispatcher.Send(command, cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopProductResponse.FromDto(dto)));
    }

    [HttpPatch("{id:guid}/status")]
    [EndpointName("setWorkshopProductStatus")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetProductStatus(
        Guid id,
        [FromBody] ActiveStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new SetWorkshopProductStatusCommand(id, request.IsActive),
            cancellationToken);

        return result.ToActionResult();
    }
}
