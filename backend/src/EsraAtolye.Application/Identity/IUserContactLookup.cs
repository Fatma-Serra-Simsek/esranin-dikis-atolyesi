namespace EsraAtolye.Application.Identity;

public sealed record UserContactDto(Guid UserId, string FullName, string Email);

public interface IUserContactLookup
{
    Task<UserContactDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
