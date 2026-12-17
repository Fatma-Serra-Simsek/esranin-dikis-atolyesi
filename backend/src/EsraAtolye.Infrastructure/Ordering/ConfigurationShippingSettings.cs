using EsraAtolye.Application.Ordering.Shipping;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Ordering;

internal sealed class ConfigurationShippingSettings(IOptions<ShippingOptions> options) : IShippingSettings
{
    public decimal Fee => options.Value.Fee;

    public decimal FreeThreshold => options.Value.FreeThreshold;
}
