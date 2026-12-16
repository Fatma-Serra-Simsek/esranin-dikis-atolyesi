using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/categories")]
[Tags("Catalog")]
public sealed class CategoriesController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointName("listCategories")]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCategories(CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new ListCategoriesQuery(), cancellationToken);
        return result.ToActionResult(items => Ok(items.Select(CategoryResponse.FromDto).ToList()));
    }
}
