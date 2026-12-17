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
            .Select(u => new UserContactDto(u.Id, u.FullName, u.Email ?? string.Empty))
            .FirstOrDefaultAsync(cancellationToken);
}
