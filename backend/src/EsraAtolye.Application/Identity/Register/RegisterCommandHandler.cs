using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.Register;

internal sealed class RegisterCommandHandler(
    IIdentityService identityService,
    IJwtTokenService jwtTokenService) : ICommandHandler<RegisterCommand, Result<AuthResultDto>>
{
    public async Task<Result<AuthResultDto>> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var registerResult = await identityService.RegisterCustomerAsync(
            command.Email.Trim(),
            command.Password,
            command.FullName.Trim(),
            string.IsNullOrWhiteSpace(command.Phone) ? null : command.Phone.Trim(),
            cancellationToken);

        if (registerResult.IsFailure)
        {
            return Result.Failure<AuthResultDto>(registerResult.Error);
        }

        var (token, expiresAt) = jwtTokenService.CreateToken(registerResult.Value);
        return Result.Success(new AuthResultDto(token, expiresAt, registerResult.Value));
    }
}
