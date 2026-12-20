using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Domain.Measurement;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EsraAtolye.Infrastructure.Measurement;

internal sealed class MeasurementProfileRepository(AppDbContext dbContext, IUnitOfWork unitOfWork)
    : IMeasurementProfileRepository
{
    public async Task<MeasurementProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<MeasurementProfile>()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public void Add(MeasurementProfile profile) => dbContext.Set<MeasurementProfile>().Add(profile);

    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
