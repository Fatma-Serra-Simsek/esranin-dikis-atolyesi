namespace EsraAtolye.Application.Ordering.Shipping;

public interface IShippingSettings
{
    decimal Fee { get; }

    decimal FreeThreshold { get; }
}
