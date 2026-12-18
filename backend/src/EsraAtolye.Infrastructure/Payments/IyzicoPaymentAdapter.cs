using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Payments;
using Iyzipay;
using Iyzipay.Model;
using Iyzipay.Request;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Payments;

public sealed class IyzicoPaymentAdapter(
    IOptions<IyzicoOptions> optionsAccessor,
    TimeProvider timeProvider) : IPaymentGateway
{
    private const string SandboxIdentityNumber = "11111111111";

    public string ProviderName => "iyzico";

    public async Task<GatewayInitializeResult> InitializeAsync(
        GatewayInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var iyzicoOptions = BuildSdkOptions();
        var (firstName, surname) = SplitName(request.Buyer.FullName);
        var formattedTotal = FormatPrice(request.Amount);

        var sdkRequest = new CreateCheckoutFormInitializeRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = request.PaymentId.ToString(),
            Price = formattedTotal,
            PaidPrice = formattedTotal,
            Currency = Currency.TRY.ToString(),
            BasketId = request.OrderId.ToString(),
            PaymentGroup = PaymentGroup.PRODUCT.ToString(),
            CallbackUrl = request.CallbackUrl,
            EnabledInstallments = [1],
            Buyer = new Buyer
            {
                Id = request.Buyer.UserId.ToString(),
                Name = firstName,
                Surname = surname,
                Email = request.Buyer.Email,
                IdentityNumber = SandboxIdentityNumber,
                RegistrationAddress = request.ShippingAddress.Address,
                Ip = string.IsNullOrWhiteSpace(request.Buyer.ClientIp) ? "127.0.0.1" : request.Buyer.ClientIp,
                City = request.ShippingAddress.City,
                Country = "Turkey"
            },
            ShippingAddress = new Address
            {
                ContactName = request.ShippingAddress.ContactName,
                City = request.ShippingAddress.City,
                Country = "Turkey",
                Description = request.ShippingAddress.Address
            },
            BillingAddress = new Address
            {
                ContactName = request.ShippingAddress.ContactName,
                City = request.ShippingAddress.City,
                Country = "Turkey",
                Description = request.ShippingAddress.Address
            },
            BasketItems = request.Items
                .Select(item => new BasketItem
                {
                    Id = item.ItemRef,
                    Name = item.Name,
                    Category1 = item.Category,
                    ItemType = item.ItemType == PaymentItemType.Shipping
                        ? BasketItemType.VIRTUAL.ToString()
                        : BasketItemType.PHYSICAL.ToString(),
                    Price = FormatPrice(item.Price)
                })
                .ToList()
        };

        var response = await CheckoutFormInitialize.Create(sdkRequest, iyzicoOptions);
        var ok = string.Equals(response.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);

        return new GatewayInitializeResult(
            ok,
            response.Token,
            response.CheckoutFormContent,
            ok ? null : response.ErrorMessage);
    }

    public async Task<GatewayRetrieveResult> RetrieveAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var iyzicoOptions = BuildSdkOptions();
        var sdkRequest = new RetrieveCheckoutFormRequest
        {
            Locale = Locale.TR.ToString(),
            Token = token
        };

        var response = await CheckoutForm.Retrieve(sdkRequest, iyzicoOptions);
        var ok = string.Equals(response.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);

        var paidPrice = decimal.TryParse(
            response.PaidPrice,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsedPaid)
            ? parsedPaid
            : 0m;

        var signatureValid = ok && VerifyCheckoutFormSignature(response, iyzicoOptions.SecretKey);

        var items = (response.PaymentItems ?? [])
            .Select(i => new GatewayRetrieveItem(
                i.ItemId ?? string.Empty,
                i.PaymentTransactionId ?? string.Empty,
                decimal.TryParse(i.PaidPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out var itemPaid)
                    ? itemPaid
                    : 0m))
            .ToArray();

        return new GatewayRetrieveResult(
            ok,
            response.ConversationId,
            response.PaymentId,
            response.PaymentStatus,
            paidPrice,
            signatureValid,
            items,
            ok ? null : response.ErrorMessage);
    }

    public async Task<GatewayRefundResult> RefundAsync(
        GatewayRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        // Iyzipay SDK'sı CancellationToken almaz; iptal yalnızca çağrılardan önce denetlenir.
        cancellationToken.ThrowIfCancellationRequested();
        var iyzicoOptions = BuildSdkOptions();
        var ip = string.IsNullOrWhiteSpace(request.ClientIp) ? "127.0.0.1" : request.ClientIp;
        var isSameDay = request.PaymentCreatedAt.UtcDateTime.Date == timeProvider.GetUtcNow().UtcDateTime.Date;

        // Aynı gün tam iade: Cancel.
        if (string.IsNullOrWhiteSpace(request.PaymentTransactionId) && isSameDay)
        {
            var cancelRequest = new CreateCancelRequest
            {
                Locale = Locale.TR.ToString(),
                PaymentId = request.ProviderPaymentId,
                Ip = ip
            };

            var cancelResponse = await Cancel.Create(cancelRequest, iyzicoOptions);
            var ok = string.Equals(cancelResponse.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);
            return new GatewayRefundResult(ok, ok ? null : cancelResponse.ErrorMessage);
        }

        // Kısmi kalem iadesi: tek kalem için Refund.
        if (!string.IsNullOrWhiteSpace(request.PaymentTransactionId))
        {
            var refundRequest = new CreateRefundRequest
            {
                Locale = Locale.TR.ToString(),
                PaymentTransactionId = request.PaymentTransactionId,
                Price = FormatPrice(request.Amount),
                Currency = Currency.TRY.ToString(),
                Ip = ip
            };

            var refundResponse = await Refund.Create(refundRequest, iyzicoOptions);
            var refundOk = string.Equals(refundResponse.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);
            return new GatewayRefundResult(refundOk, refundOk ? null : refundResponse.ErrorMessage);
        }

        // Ertesi gün tam iade: iyzico Refund API kalem işlem numarası istediği için her kalem ayrı iade edilir.
        if (request.Items is null || request.Items.Count == 0)
        {
            return new GatewayRefundResult(false, "Ertesi gün iadesi için kalem işlem numaraları bulunamadı.");
        }

        var refundedTransactionIds = new List<string>();
        foreach (var item in request.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var itemRefundRequest = new CreateRefundRequest
            {
                Locale = Locale.TR.ToString(),
                PaymentTransactionId = item.PaymentTransactionId,
                Price = FormatPrice(item.Amount),
                Currency = Currency.TRY.ToString(),
                Ip = ip
            };

            var itemRefundResponse = await Refund.Create(itemRefundRequest, iyzicoOptions);
            var itemOk = string.Equals(itemRefundResponse.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);
            if (!itemOk)
            {
                // Önceki kalemler iade edilmiş olabilir; çağıran onları kalem bazında işaretler.
                return new GatewayRefundResult(false, itemRefundResponse.ErrorMessage, refundedTransactionIds);
            }

            refundedTransactionIds.Add(item.PaymentTransactionId);
        }

        return new GatewayRefundResult(true, null, refundedTransactionIds);
    }

    private Iyzipay.Options BuildSdkOptions()
    {
        var cfg = optionsAccessor.Value;
        return new Iyzipay.Options
        {
            BaseUrl = cfg.BaseUrl,
            ApiKey = cfg.ApiKey,
            SecretKey = cfg.SecretKey
        };
    }

    internal static bool VerifyCheckoutFormSignature(CheckoutForm response, string secretKey)
    {
        if (string.IsNullOrWhiteSpace(response.Signature) || string.IsNullOrWhiteSpace(secretKey))
        {
            return false;
        }

        // iyzico CheckoutForm Retrieve imza kuralı:
        // [paymentStatus, paymentId, currency, basketId, conversationId, paidPrice, price, token]
        var dataToSign = string.Join(
            ':',
            response.PaymentStatus ?? string.Empty,
            response.PaymentId ?? string.Empty,
            response.Currency ?? string.Empty,
            response.BasketId ?? string.Empty,
            response.ConversationId ?? string.Empty,
            NormalizeSignaturePrice(response.PaidPrice),
            NormalizeSignaturePrice(response.Price),
            response.Token ?? string.Empty);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var computedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(dataToSign));
        var computedHex = Convert.ToHexStringLower(computedBytes);

        var expectedBytes = Encoding.UTF8.GetBytes(response.Signature.Trim().ToLowerInvariant());
        var actualBytes = Encoding.UTF8.GetBytes(computedHex);

        return expectedBytes.Length == actualBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private static string NormalizeSignaturePrice(string? price)
    {
        if (string.IsNullOrWhiteSpace(price))
        {
            return string.Empty;
        }

        if (!decimal.TryParse(price, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            return price;
        }

        // iyzico imza metninde sondaki gereksiz ondalık sıfırları keser (ör. 10.00 -> 10.0, 12.50 -> 12.5).
        var normalized = parsed.ToString("0.0#", CultureInfo.InvariantCulture);
        return normalized;
    }

    private static string FormatPrice(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero)
            .ToString("0.00", CultureInfo.InvariantCulture);

    private static (string FirstName, string Surname) SplitName(string fullName)
    {
        var trimmed = (fullName ?? string.Empty).Trim();
        var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => ("Müşteri", "Müşteri"),
            1 => (parts[0], parts[0]),
            _ => (string.Join(' ', parts[..^1]), parts[^1])
        };
    }
}
