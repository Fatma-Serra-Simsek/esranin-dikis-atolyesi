using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/fabrics")]
[Tags("Catalog")]
public sealed class FabricsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointName("listFabrics")]
    [ProducesResponseType<FabricPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListFabrics(
        [FromQuery] string? type = null,
        [FromQuery] string? color = null,
        [FromQuery] string? composition = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(
            new ListFabricsQuery(type, color, composition, minPrice, maxPrice, page, pageSize),
            cancellationToken);

        return result.ToActionResult(dto => Ok(FabricPageResponse.FromDto(dto)));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointName("getFabric")]
    [ProducesResponseType<FabricDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFabric(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetFabricQuery(id), cancellationToken);
        return result.ToActionResult(dto => Ok(FabricDetailResponse.FromDto(dto)));
    }
}
