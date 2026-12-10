namespace EsraAtolye.Application.Identity;

public interface IJwtTokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) CreateToken(CurrentUserDto user);
}
