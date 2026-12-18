namespace EsraAtolye.Infrastructure.Ordering;

public sealed class ShippingOptions
{
    public const string SectionName = "Shipping";

    public decimal Fee { get; set; } = 90.00m;

    public decimal FreeThreshold { get; set; } = 1500.00m;
}
