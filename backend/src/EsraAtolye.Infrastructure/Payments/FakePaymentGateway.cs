using System.Collections.Concurrent;
using System.Net;
using EsraAtolye.Application.Payments;

namespace EsraAtolye.Infrastructure.Payments;

public sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly ConcurrentDictionary<Guid, GatewayInitializeRequest> _initialized = new();
    private readonly ConcurrentQueue<GatewayRefundRequest> _refunds = new();

    public string ProviderName => "Fake";

    public IReadOnlyCollection<GatewayRefundRequest> RecordedRefunds => _refunds.ToArray();

    /// <summary>Testlerde iade hatası denemek için: true iken bütün iadeler başarısız döner.</summary>
    public bool FailRefunds { get; set; }

    public Task<GatewayInitializeResult> InitializeAsync(
        GatewayInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        _initialized[request.PaymentId] = request;

        var callbackUrl = WebUtility.HtmlEncode(request.CallbackUrl);
        var successToken = WebUtility.HtmlEncode($"fake:{request.PaymentId}:success");
        var failToken = WebUtility.HtmlEncode($"fake:{request.PaymentId}:fail");

        var html =
            $$"""
              <div class="fake-payment-form" data-payment-id="{{request.PaymentId}}">
                <p>Test ödeme ekranı (Fake sağlayıcı)</p>
                <form method="post" action="{{callbackUrl}}" style="display:inline-block;margin-right:8px;">
                  <input type="hidden" name="token" value="{{successToken}}" />
                  <button type="submit">Başarılı öde</button>
                </form>
                <form method="post" action="{{callbackUrl}}" style="display:inline-block;">
                  <input type="hidden" name="token" value="{{failToken}}" />
                  <button type="submit">Başarısız öde</button>
                </form>
              </div>
              """;

        return Task.FromResult(new GatewayInitializeResult(true, $"fake:{request.PaymentId}:pending", html, null));
    }

    public Task<GatewayRetrieveResult> RetrieveAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult(InvalidResult("Token boş."));
        }

        var parts = token.Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length < 3 || !string.Equals(parts[0], "fake", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(InvalidResult("Geçersiz sahte token."));
        }

        if (!Guid.TryParse(parts[1], out var paymentId))
        {
            return Task.FromResult(InvalidResult("Geçersiz ödeme kimliği."));
        }

        var mode = parts[2].ToLowerInvariant();
        var hasInit = _initialized.TryGetValue(paymentId, out var init);
        var amount = hasInit ? init!.Amount : 0m;

        var items = hasInit
            ? init!.Items
                .Select((item, idx) => new GatewayRetrieveItem(
                    item.ItemRef,
                    $"fake_tx_{paymentId:N}_{idx + 1}",
                    item.Price))
                .ToArray()
            : [];

        return Task.FromResult(mode switch
        {
            "success" => new GatewayRetrieveResult(
                true,
                paymentId.ToString(),
                $"fake_pay_{paymentId:N}",
                "SUCCESS",
                amount,
                true,
                items,
                null),
            "fail" => new GatewayRetrieveResult(
                true,
                paymentId.ToString(),
                $"fake_pay_{paymentId:N}",
                "FAILURE",
                0m,
                true,
                [],
                "Test ödemesi başarısız."),
            "bad-signature" => new GatewayRetrieveResult(
                true,
                paymentId.ToString(),
                $"fake_pay_{paymentId:N}",
                "SUCCESS",
                amount,
                false,
                items,
                null),
            "tampered-price" => new GatewayRetrieveResult(
                true,
                paymentId.ToString(),
                $"fake_pay_{paymentId:N}",
                "SUCCESS",
                amount + 1m,
                true,
                items,
                null),
            _ => InvalidResult("Bilinmeyen sahte token modu.")
        });
    }

    public Task<GatewayRefundResult> RefundAsync(
        GatewayRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        if (FailRefunds)
        {
            return Task.FromResult(new GatewayRefundResult(false, "Test iadesi başarısız."));
        }

        _refunds.Enqueue(request);
        return Task.FromResult(new GatewayRefundResult(true, null));
    }

    private static GatewayRetrieveResult InvalidResult(string message) =>
        new(false, null, null, null, 0m, false, [], message);
}
