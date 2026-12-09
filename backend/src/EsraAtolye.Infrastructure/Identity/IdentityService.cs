using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace EsraAtolye.Infrastructure.Identity;

internal sealed class IdentityService(
    UserManager<ApplicationUser> userManager) : IIdentityService
{
    private static readonly Error InvalidCredentials =
        Error.Unauthorized("Identity.InvalidCredentials", "E-posta veya şifre hatalı.");

    private static readonly Error AccountLocked =
        Error.Unauthorized("Identity.AccountLocked", "Çok fazla hatalı deneme yaptınız. 5 dakika sonra tekrar deneyin.");

    private static readonly Error AccountFrozen =
        Error.Unauthorized("Identity.AccountFrozen", "Hesabınız dondurulmuştur.");

    public async Task<Result<CurrentUserDto>> RegisterCustomerAsync(
        string email,
        string password,
        string fullName,
        string? phone,
        CancellationToken cancellationToken)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Result.Failure<CurrentUserDto>(
                Error.Conflict("Identity.EmailAlreadyExists", "Bu e-posta adresi zaten kayıtlı."));
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phone,
            IsFrozen = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return Result.Failure<CurrentUserDto>(
                    Error.Conflict("Identity.EmailAlreadyExists", "Bu e-posta adresi zaten kayıtlı."));
            }

            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return Result.Failure<CurrentUserDto>(Error.Validation("Identity.RegistrationFailed", message));
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Customer);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            var message = string.Join(" ", roleResult.Errors.Select(e => e.Description));
            return Result.Failure<CurrentUserDto>(Error.Validation("Identity.RoleAssignmentFailed", message));
        }

        return Result.Success(ToDto(user, [Roles.Customer]));
    }

    public async Task<Result<CurrentUserDto>> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return Result.Failure<CurrentUserDto>(InvalidCredentials);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Result.Failure<CurrentUserDto>(AccountLocked);
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            if (await userManager.IsLockedOutAsync(user))
            {
                return Result.Failure<CurrentUserDto>(AccountLocked);
            }

            return Result.Failure<CurrentUserDto>(InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);

        // Dondurulmuş hesap mesajı yalnızca şifre doğruysa gösterilir.
        if (user.IsFrozen)
        {
            return Result.Failure<CurrentUserDto>(AccountFrozen);
        }

        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        return Result.Success(ToDto(user, roles));
    }

    public async Task<Result<CurrentUserDto>> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure<CurrentUserDto>(
                Error.NotFound("Identity.UserNotFound", "Kullanıcı bulunamadı."));
        }

        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        return Result.Success(ToDto(user, roles));
    }

    private static CurrentUserDto ToDto(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FullName, user.PhoneNumber, roles);
}