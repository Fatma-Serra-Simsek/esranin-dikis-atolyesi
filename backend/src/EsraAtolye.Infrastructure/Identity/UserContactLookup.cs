using EsraAtolye.Application.Identity;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Identity;

internal sealed class UserContactLookup(AppDbContext dbContext) : IUserContactLookup
{
    public async Task<UserContactDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserContactDto(u.Id, u.FullName, u.Email ?? string.Empty, u.PhoneNumber))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, UserContactDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, UserContactDto>();
        }

        var ids = userIds.Distinct().ToArray();
        return await dbContext.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new UserContactDto(u.Id, u.FullName, u.Email ?? string.Empty, u.PhoneNumber))
            .ToDictionaryAsync(u => u.UserId, cancellationToken);
    }
}
