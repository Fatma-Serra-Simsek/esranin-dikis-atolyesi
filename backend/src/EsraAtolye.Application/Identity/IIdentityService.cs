using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity;

public interface IIdentityService
{
    Task<Result<CurrentUserDto>> RegisterCustomerAsync(
        string email,
        string password,
        string fullName,
        string? phone,
        CancellationToken cancellationToken);

    Task<Result<CurrentUserDto>> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<Result<CurrentUserDto>> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
