using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Payments;
using EsraAtolye.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace EsraAtolye.IntegrationTests.Payments;

public sealed class IyzicoSandboxTests
{
    [Fact]
    [Trait("Category", "IyzicoSandbox")]
    public async Task Sandbox_initialize_succeeds_when_keys_are_configured()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var apiKey = config["Iyzico:ApiKey"];
        var secretKey = config["Iyzico:SecretKey"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(secretKey))
        {
            // Anahtar tanımlı değilse CI ve anahtarsız makinelerde atlanır.
            return;
        }

        var options = Options.Create(new IyzicoOptions
        {
            BaseUrl = config["Iyzico:BaseUrl"] ?? "https://sandbox-api.iyzipay.com",
            ApiKey = apiKey,
            SecretKey = secretKey
        });

        var adapter = new IyzicoPaymentAdapter(options, TimeProvider.System);
        var result = await adapter.InitializeAsync(new GatewayInitializeRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100.00m,
            "http://localhost:5080/api/payments/iyzico/callback",
            new PaymentBuyer(Guid.NewGuid(), "Ayşe Yılmaz", "ayse@example.test", "127.0.0.1"),
            new PaymentAddressSnapshot("Ayşe Yılmaz", "İstanbul", "Caferağa Mah. Moda Cad. No: 10"),
            [new PaymentBasketItem("item-1", PaymentItemType.OrderItem, "Keten Elbise", "Hazır Ürün", 100.00m)]));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.False(string.IsNullOrWhiteSpace(result.CheckoutFormContent));
    }
}
