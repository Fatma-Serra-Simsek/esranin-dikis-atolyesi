using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EsraAtolye.Application.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EsraAtolye.Api.Identity;

internal sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    public (string AccessToken, DateTimeOffset ExpiresAt) CreateToken(CurrentUserDto user)
    {
        var jwt = options.Value;
        var keyBytes = Encoding.UTF8.GetBytes(jwt.SigningKey);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey en az 32 bayt olmalıdır. Değeri dotnet user-secrets ile girin.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(jwt.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName)
        };

        foreach (var role in user.Roles)
        {
            claims.Add(new Claim("role", role));
        }

        var credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
