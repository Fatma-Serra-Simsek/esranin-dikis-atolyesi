namespace EsraAtolye.Application.Ordering.Orders;

public interface IOrderReader
{
    Task<OrderDetailDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
