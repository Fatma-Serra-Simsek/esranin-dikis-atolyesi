using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/products")]
[Tags("Catalog")]
public sealed class ProductsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointName("listProducts")]
    [ProducesResponseType<ProductPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListProducts(
        [FromQuery] string? category = null,
        [FromQuery] string? size = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] string? sort = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(
            new ListProductsQuery(category, size, minPrice, maxPrice, sort, page, pageSize),
            cancellationToken);

        return result.ToActionResult(dto => Ok(ProductPageResponse.FromDto(dto)));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointName("getProduct")]
    [ProducesResponseType<ProductDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetProductQuery(id), cancellationToken);
        return result.ToActionResult(dto => Ok(ProductDetailResponse.FromDto(dto)));
    }
}
