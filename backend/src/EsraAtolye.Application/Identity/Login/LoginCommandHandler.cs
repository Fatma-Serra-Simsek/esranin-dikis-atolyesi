using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.Login;

internal sealed class LoginCommandHandler(
    IIdentityService identityService,
    IJwtTokenService jwtTokenService) : ICommandHandler<LoginCommand, Result<AuthResultDto>>
{
    public async Task<Result<AuthResultDto>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var userResult = await identityService.ValidateCredentialsAsync(
            command.Email.Trim(),
            command.Password,
            cancellationToken);

        if (userResult.IsFailure)
        {
            return Result.Failure<AuthResultDto>(userResult.Error);
        }

        var (token, expiresAt) = jwtTokenService.CreateToken(userResult.Value);
        return Result.Success(new AuthResultDto(token, expiresAt, userResult.Value));
    }
}
