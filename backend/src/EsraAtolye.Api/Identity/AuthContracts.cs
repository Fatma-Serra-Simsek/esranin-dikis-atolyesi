using EsraAtolye.Application.Identity;

namespace EsraAtolye.Api.Identity;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string FullName,
    string? Phone);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    IReadOnlyList<string> Roles)
{
    public static CurrentUserResponse FromDto(CurrentUserDto dto) =>
        new(dto.Id, dto.Email, dto.FullName, dto.Phone, dto.Roles);
}

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    CurrentUserResponse User)
{
    public static AuthResponse FromDto(AuthResultDto dto) =>
        new(dto.AccessToken, dto.ExpiresAt, CurrentUserResponse.FromDto(dto.User));
}
