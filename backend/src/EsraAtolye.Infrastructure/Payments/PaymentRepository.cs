using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Payments;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Payments;

internal sealed class PaymentRepository(AppDbContext dbContext) : IPaymentRepository
{
    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Payment>()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Payment?> GetByProviderTokenAsync(string token, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Payment>()
            .FirstOrDefaultAsync(p => p.ProviderToken == token, cancellationToken);

    public void Add(Payment payment) => dbContext.Set<Payment>().Add(payment);
}
