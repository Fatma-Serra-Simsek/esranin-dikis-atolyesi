using EsraAtolye.Api.Common;
using EsraAtolye.Application.Catalog.Workshop;
using EsraAtolye.Application.Common.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EsraAtolye.Api.Catalog;

[ApiController]
[Route("api/workshop/uploads")]
[Tags("Catalog")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopUploadsController(IDispatcher dispatcher) : ControllerBase
{
    public const long MaxRequestBodyBytes = 6 * 1024 * 1024;

    [HttpPost]
    [EndpointName("uploadWorkshopImage")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBodyBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBodyBytes)]
    [RejectOversizedRequest(MaxRequestBodyBytes)]
    [ProducesResponseType<UploadResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] string? target,
        CancellationToken cancellationToken)
    {
        await using var stream = file?.OpenReadStream();
        var command = new UploadWorkshopImageCommand(
            stream,
            file?.Length ?? 0,
            file?.FileName,
            target);

        var result = await dispatcher.Send(command, cancellationToken);
        return result.ToActionResult(dto => StatusCode(StatusCodes.Status201Created, new UploadResponse(dto.Url)));
    }

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class RejectOversizedRequestAttribute(long maxBytes) : Attribute, IAsyncResourceFilter
    {
        public Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            if (context.HttpContext.Request.ContentLength is long contentLength && contentLength > maxBytes)
            {
                var problem = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.14",
                    Title = "İstek boyutu çok büyük",
                    Status = StatusCodes.Status413PayloadTooLarge,
                    Detail = "Gönderilen istek izin verilen boyut sınırını aşıyor."
                };
                problem.Extensions["traceId"] =
                    System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                var result = new ObjectResult(problem)
                {
                    StatusCode = StatusCodes.Status413PayloadTooLarge
                };
                result.ContentTypes.Add("application/problem+json");
                context.Result = result;
                return Task.CompletedTask;
            }

            return next();
        }
    }
}
