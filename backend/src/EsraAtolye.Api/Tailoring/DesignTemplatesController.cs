using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Tailoring.Templates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Tailoring;

[ApiController]
[Route("api/design/templates")]
[Tags("Tailoring")]
[AllowAnonymous]
public sealed class DesignTemplatesController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listDesignTemplates")]
    [ProducesResponseType<IReadOnlyList<GarmentTemplateResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListDesignTemplates(CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new ListDesignTemplatesQuery(), cancellationToken);
        return result.ToActionResult(dtos => Ok(dtos.Select(GarmentTemplateResponse.FromDto).ToArray()));
    }

    [HttpGet("{id:guid}/options")]
    [EndpointName("getDesignTemplateOptions")]
    [ProducesResponseType<TemplateOptionsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDesignTemplateOptions(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetDesignTemplateOptionsQuery(id), cancellationToken);
        return result.ToActionResult(dto => Ok(TemplateOptionsResponse.FromDto(dto)));
    }
}
