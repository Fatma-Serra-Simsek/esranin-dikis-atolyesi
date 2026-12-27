namespace EsraAtolye.Application.Ordering.Orders;

public interface IOrderReader
{
    Task<OrderDetailDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Özel siparişi kalem olarak içeren ödenmiş siparişler (bildirimler için; g7-05).</summary>
    Task<IReadOnlyList<OrderDetailDto>> ListPaidByCustomOrderIdAsync(Guid customOrderId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OrderDetailDto>>([]);
}
