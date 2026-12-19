using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Measurement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Measurement;

/// <summary>Ölçü profili uçları. Ölçüler kişisel veridir; loglanmaz.</summary>
[ApiController]
[Route("api/measurements/profile")]
[Tags("Measurement")]
[Authorize]
public sealed class MeasurementProfileController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("getMeasurementProfile")]
    [ProducesResponseType<MeasurementProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMeasurementProfile(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new GetMeasurementProfileQuery(userId), cancellationToken);
        return result.ToActionResult(dto => Ok(MeasurementProfileResponse.FromDto(dto)));
    }

    [HttpPut]
    [EndpointName("saveMeasurementProfile")]
    [ProducesResponseType<MeasurementProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SaveMeasurementProfile(
        MeasurementProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new SaveMeasurementProfileCommand(
                userId,
                request.Name,
                request.Values?.Select(v => new MeasurementValueDto(v.MeasurementCode, v.ValueCm)).ToArray()),
            cancellationToken);

        return result.ToActionResult(dto => Ok(MeasurementProfileResponse.FromDto(dto)));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
