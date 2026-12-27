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

    public async Task<Payment?> GetPaidByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Payment>()
            .Where(p => p.OrderId == orderId
                        && (p.Status == PaymentStatus.Succeeded
                            || p.Status == PaymentStatus.PartiallyRefunded
                            || p.Status == PaymentStatus.RefundFailed))
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Payment payment) => dbContext.Set<Payment>().Add(payment);
}
