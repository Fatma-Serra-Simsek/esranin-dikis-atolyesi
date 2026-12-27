namespace EsraAtolye.Application.Identity;

/// <param name="Phone">Kullanıcının kayıtlı telefonu; yoksa null (g7-01).</param>
public sealed record UserContactDto(Guid UserId, string FullName, string Email, string? Phone = null);

public interface IUserContactLookup
{
    Task<UserContactDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Liste ekranları için toplu okuma (g7-01, g7-03); bulunamayan kullanıcı sözlükte yer almaz.</summary>
    async Task<IReadOnlyDictionary<Guid, UserContactDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<Guid, UserContactDto>();
        foreach (var userId in userIds.Distinct())
        {
            if (await GetByIdAsync(userId, cancellationToken) is { } contact)
            {
                result[userId] = contact;
            }
        }

        return result;
    }
}
