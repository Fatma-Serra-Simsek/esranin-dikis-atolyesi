namespace EsraAtolye.Application.Identity;

public sealed record CurrentUserDto(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    IReadOnlyList<string> Roles);

public sealed record AuthResultDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    CurrentUserDto User);
