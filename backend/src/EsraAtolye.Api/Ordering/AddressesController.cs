using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Addresses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

[ApiController]
[Route("api/addresses")]
[Tags("Ordering")]
[Authorize]
public sealed class AddressesController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listAddresses")]
    [ProducesResponseType<IReadOnlyList<AddressResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListAddresses(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new ListAddressesQuery(userId), cancellationToken);
        return result.ToActionResult(dtos => Ok(dtos.Select(AddressResponse.FromDto).ToArray()));
    }

    [HttpPost]
    [EndpointName("createAddress")]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAddress(AddressRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new CreateAddressCommand(
                userId,
                request.Title,
                request.FullName,
                request.Phone,
                request.City,
                request.District,
                request.AddressLine,
                request.IsDefault),
            cancellationToken);

        return result.ToActionResult(dto => StatusCode(StatusCodes.Status201Created, AddressResponse.FromDto(dto)));
    }

    [HttpPut("{id:guid}")]
    [EndpointName("updateAddress")]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAddress(Guid id, AddressRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new UpdateAddressCommand(
                userId,
                id,
                request.Title,
                request.FullName,
                request.Phone,
                request.City,
                request.District,
                request.AddressLine,
                request.IsDefault),
            cancellationToken);

        return result.ToActionResult(dto => Ok(AddressResponse.FromDto(dto)));
    }

    [HttpDelete("{id:guid}")]
    [EndpointName("deleteAddress")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(new DeleteAddressCommand(userId, id), cancellationToken);
        return result.ToActionResult();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
