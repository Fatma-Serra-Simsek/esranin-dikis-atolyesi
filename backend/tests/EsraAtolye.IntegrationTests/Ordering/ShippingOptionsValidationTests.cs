using EsraAtolye.Infrastructure.Ordering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EsraAtolye.IntegrationTests.Ordering;

public sealed class ShippingOptionsValidationTests
{
    [Theory]
    [InlineData("-1", "1500")]
    [InlineData("90", "-10")]
    public void Negative_shipping_settings_fail_options_validation(string fee, string threshold)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Shipping:Fee"] = fee,
                ["Shipping:FreeThreshold"] = threshold
            })
            .Build();

        var services = new ServiceCollection();
        services.AddOptions<ShippingOptions>()
            .Bind(config.GetSection(ShippingOptions.SectionName))
            .Validate(o => o.Fee >= 0m, "Shipping:Fee 0 veya daha büyük olmalıdır.")
            .Validate(o => o.FreeThreshold >= 0m, "Shipping:FreeThreshold 0 veya daha büyük olmalıdır.")
            .ValidateOnStart();

        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            _ = provider.GetRequiredService<IOptions<ShippingOptions>>().Value);
    }
}
