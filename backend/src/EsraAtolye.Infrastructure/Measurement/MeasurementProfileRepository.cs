using EsraAtolye.Application.Measurement;
using EsraAtolye.Domain.Measurement;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Measurement;

internal sealed class MeasurementProfileRepository(AppDbContext dbContext) : IMeasurementProfileRepository
{
    public async Task<MeasurementProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<MeasurementProfile>()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public void Add(MeasurementProfile profile) => dbContext.Set<MeasurementProfile>().Add(profile);
}
