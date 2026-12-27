using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Notifications;

/// <summary>
/// G7 bildirimleri (g7-05; Observer). Olayı yayımlayan modül kimin dinlediğini bilmez. Hangi olayda kime e-posta
/// gideceği G7 ortak kararlarındaki tablodadır. Gönderim hatası sipariş numarasıyla loglanır, işlemi geri almaz.
/// </summary>
internal sealed class NotificationMailer(IEmailSender emailSender, IAppLogger<NotificationMailer> logger)
{
    public async Task TrySendAsync(string recipient, EmailContent content, string orderNo, string kind, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(recipient))
        {
            logger.LogWarning("E-posta alıcısı boş ({EmailKind}). OrderNo: {OrderNo}", kind, orderNo);
            return;
        }

        try
        {
            await emailSender.SendAsync(recipient, content.Subject, content.HtmlBody, content.TextBody, cancellationToken);
        }
        catch (Exception ex)
        {
            // E-posta adresi ve teslimat adresi loglanmaz; yalnızca sipariş numarası yazılır.
            logger.LogError(ex, "E-posta gönderilemedi ({EmailKind}). OrderNo: {OrderNo}", kind, orderNo);
        }
    }
}

internal static class NotificationLinks
{
    public static string Panel(INotificationSettings settings, Guid customOrderId) =>
        $"{settings.FrontendBaseUrl.TrimEnd('/')}/panel/ozel-siparis/{customOrderId}";

    public static string CustomerCustomOrder(INotificationSettings settings, Guid customOrderId) =>
        $"{settings.FrontendBaseUrl.TrimEnd('/')}/siparislerim/ozel/{customOrderId}";

    public static string CustomerOrder(INotificationSettings settings, Guid orderId) =>
        $"{settings.FrontendBaseUrl.TrimEnd('/')}/siparislerim/{orderId}";
}

/// <summary>QuoteRequested → Esra: "Yeni teklif talebi: OZ-…" (24 saat hedefi; BR-02).</summary>
internal sealed class QuoteRequestedEmailHandler(
    ICustomOrderCartInfo customOrders,
    IUserContactLookup userContactLookup,
    INotificationSettings settings,
    NotificationMailer mailer,
    IAppLogger<QuoteRequestedEmailHandler> logger) : IDomainEventHandler<QuoteRequested>
{
    public async Task Handle(QuoteRequested domainEvent, CancellationToken cancellationToken)
    {
        try
        {
            var info = (await customOrders.GetAsync([domainEvent.CustomOrderId], cancellationToken)).GetValueOrDefault(domainEvent.CustomOrderId);
            var customer = await userContactLookup.GetByIdAsync(domainEvent.UserId, cancellationToken);
            var content = CustomOrderEmailTemplates.Build(
                $"Yeni teklif talebi: {domainEvent.OrderNo}",
                $"Yeni teklif talebi: {domainEvent.OrderNo}",
                ["Hedef: 24 saat içinde teklif."],
                [
                    ("Sipariş no", domainEvent.OrderNo),
                    ("Müşteri", customer?.FullName ?? "-"),
                    ("Model", info?.TemplateName ?? "-")
                ],
                null,
                "Talebi panelde incele",
                NotificationLinks.Panel(settings, domainEvent.CustomOrderId));
            await mailer.TrySendAsync(settings.WorkshopEmail, content, domainEvent.OrderNo, "yeni teklif talebi", cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Teklif talebi e-postası hazırlanamadı. OrderNo: {OrderNo}", domainEvent.OrderNo);
        }
    }
}

/// <summary>QuoteProvided → müşteri: "Teklifiniz hazır: OZ-…" (fiyat kargo hariç, teslim süresi, geçerlilik).</summary>
internal sealed class QuoteProvidedEmailHandler(
    ICustomOrderCartInfo customOrders,
    IUserContactLookup userContactLookup,
    INotificationSettings settings,
    NotificationMailer mailer,
    IAppLogger<QuoteProvidedEmailHandler> logger) : IDomainEventHandler<QuoteProvided>
{
    public async Task Handle(QuoteProvided domainEvent, CancellationToken cancellationToken)
    {
        try
        {
            var info = (await customOrders.GetAsync([domainEvent.CustomOrderId], cancellationToken)).GetValueOrDefault(domainEvent.CustomOrderId);
            var customer = await userContactLookup.GetByIdAsync(domainEvent.UserId, cancellationToken);
            var rows = new List<(string, string)>
            {
                ("Sipariş no", domainEvent.OrderNo),
                ("Fiyat", $"{CustomOrderEmailTemplates.FormatTry(domainEvent.Price)} (Kargo hariç; sepette eklenir)")
            };
            if (info?.LatestQuoteDeliveryDays is { } days)
            {
                rows.Add(("Teslim süresi", $"{days} gün"));
            }

            rows.Add(("Geçerlilik", CustomOrderEmailTemplates.FormatDateTime(domainEvent.ValidUntil)));

            var content = CustomOrderEmailTemplates.Build(
                $"Teklifiniz hazır: {domainEvent.OrderNo}",
                $"Teklifiniz hazır: {domainEvent.OrderNo}",
                [$"Merhaba {customer?.FullName ?? string.Empty}, özel dikim talebiniz için teklifimiz hazır. Onaylayıp sepete ekleyebilirsiniz."],
                rows,
                null,
                "Teklifi gör",
                NotificationLinks.CustomerCustomOrder(settings, domainEvent.CustomOrderId));
            await mailer.TrySendAsync(customer?.Email ?? string.Empty, content, domainEvent.OrderNo, "teklif hazır", cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Teklif e-postası hazırlanamadı. OrderNo: {OrderNo}", domainEvent.OrderNo);
        }
    }
}

/// <summary>
/// CustomOrderStatusChanged: Rejected ve Paid → Esra; Cutting, Completed, Shipped ve Cancelled → müşteri.
/// Approved ve Sewing için e-posta yoktur (müşteri için kesim ve dikim tek "Hazırlanıyor" aşamasıdır).
/// Together siparişinde özel dikim kargolanınca e-posta siparişteki bütün kalemleri yazar.
/// </summary>
internal sealed class CustomOrderStatusChangedEmailHandler(
    ICustomOrderCartInfo customOrders,
    IOrderReader orderReader,
    IUserContactLookup userContactLookup,
    INotificationSettings settings,
    NotificationMailer mailer,
    IAppLogger<CustomOrderStatusChangedEmailHandler> logger) : IDomainEventHandler<CustomOrderStatusChanged>
{
    public async Task Handle(CustomOrderStatusChanged e, CancellationToken cancellationToken)
    {
        if (e.ToStatus is not (CustomOrderStatus.Rejected or CustomOrderStatus.Paid or CustomOrderStatus.Cutting
            or CustomOrderStatus.Completed or CustomOrderStatus.Shipped or CustomOrderStatus.Cancelled))
        {
            return;
        }

        try
        {
            var info = (await customOrders.GetAsync([e.CustomOrderId], cancellationToken)).GetValueOrDefault(e.CustomOrderId);
            var customer = await userContactLookup.GetByIdAsync(e.UserId, cancellationToken);
            var model = info?.TemplateName ?? "-";

            if (e.ToStatus is CustomOrderStatus.Rejected or CustomOrderStatus.Paid)
            {
                var title = e.ToStatus == CustomOrderStatus.Rejected
                    ? $"Teklif reddedildi: {e.OrderNo}"
                    : $"Özel sipariş ödendi: {e.OrderNo}";
                var paragraph = e.ToStatus == CustomOrderStatus.Rejected
                    ? "Müşteri teklifi reddetti."
                    : "Müşteri özel siparişin ödemesini yaptı; kesime alabilirsiniz.";
                var content = CustomOrderEmailTemplates.Build(
                    title,
                    title,
                    [paragraph],
                    [("Sipariş no", e.OrderNo), ("Müşteri", customer?.FullName ?? "-"), ("Model", model)],
                    null,
                    "Panelde aç",
                    NotificationLinks.Panel(settings, e.CustomOrderId));
                await mailer.TrySendAsync(settings.WorkshopEmail, content, e.OrderNo, $"özel sipariş {e.ToStatus}", cancellationToken);
                return;
            }

            var greeting = $"Merhaba {customer?.FullName ?? string.Empty},";
            var link = NotificationLinks.CustomerCustomOrder(settings, e.CustomOrderId);
            EmailContent customerContent;
            switch (e.ToStatus)
            {
                case CustomOrderStatus.Cutting:
                    customerContent = CustomOrderEmailTemplates.Build(
                        $"Siparişiniz hazırlanıyor: {e.OrderNo}",
                        $"Siparişiniz hazırlanıyor: {e.OrderNo}",
                        [greeting, "Özel dikim siparişiniz hazırlanıyor."],
                        [("Sipariş no", e.OrderNo), ("Model", model), ("Durum", "Hazırlanıyor")],
                        null,
                        "Siparişlerim",
                        link);
                    break;
                case CustomOrderStatus.Completed:
                    customerContent = CustomOrderEmailTemplates.Build(
                        $"Siparişiniz tamamlandı: {e.OrderNo}",
                        $"Siparişiniz tamamlandı: {e.OrderNo}",
                        [greeting, "Özel dikim siparişiniz tamamlandı. Bizi tercih ettiğiniz için teşekkür ederiz."],
                        [("Sipariş no", e.OrderNo), ("Model", model), ("Durum", "Tamamlandı")],
                        null,
                        "Siparişlerim",
                        link);
                    break;
                case CustomOrderStatus.Shipped:
                {
                    var together = await TogetherItemsAsync(e.CustomOrderId, cancellationToken);
                    customerContent = CustomOrderEmailTemplates.Build(
                        $"Siparişiniz kargoda: {e.OrderNo}",
                        $"Siparişiniz kargoda: {e.OrderNo}",
                        together.Count > 1
                            ? [greeting, "Özel dikim siparişiniz ve siparişinizdeki hazır ürünler aynı kargoyla gönderildi."]
                            : [greeting, "Özel dikim siparişiniz kargoya verildi."],
                        [("Sipariş no", e.OrderNo), ("Kargo takip no", e.TrackingNo ?? "-"), ("Durum", "Kargoda")],
                        together.Count > 1 ? together : null,
                        "Siparişlerim",
                        link);
                    break;
                }
                default:
                {
                    var refund = await RefundAmountAsync(e.CustomOrderId, info, cancellationToken);
                    customerContent = CustomOrderEmailTemplates.Build(
                        $"Siparişiniz iptal edildi: {e.OrderNo}",
                        $"Siparişiniz iptal edildi: {e.OrderNo}",
                        [greeting, "Özel dikim siparişiniz iptal edildi. İptal edilen kısmın ödemesi iade edildi."],
                        [("Sipariş no", e.OrderNo), ("İade tutarı", CustomOrderEmailTemplates.FormatTry(refund))],
                        null,
                        "Siparişlerim",
                        link);
                    break;
                }
            }

            await mailer.TrySendAsync(customer?.Email ?? string.Empty, customerContent, e.OrderNo, $"özel sipariş {e.ToStatus}", cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Özel sipariş durum e-postası hazırlanamadı. OrderNo: {OrderNo}", e.OrderNo);
        }
    }

    /// <summary>Together siparişinde aynı kargoyla giden bütün kalemlerin adları.</summary>
    private async Task<IReadOnlyList<string>> TogetherItemsAsync(Guid customOrderId, CancellationToken cancellationToken)
    {
        var order = (await orderReader.ListPaidByCustomOrderIdAsync(customOrderId, cancellationToken))
            .FirstOrDefault(o => o.ShippingMode == ShippingMode.Together
                                 && o.Status is OrderStatus.Paid or OrderStatus.Preparing or OrderStatus.Shipped
                                 && o.Items.Any(i => i.Kind == OrderItemKind.Product));
        return order is null
            ? []
            : order.Items.Select(i => i.Quantity > 1 ? $"{i.ProductName} x {i.Quantity}" : i.ProductName).ToArray();
    }

    private async Task<decimal> RefundAmountAsync(Guid customOrderId, CustomOrderCartInfoDto? info, CancellationToken cancellationToken)
    {
        var order = (await orderReader.ListPaidByCustomOrderIdAsync(customOrderId, cancellationToken)).FirstOrDefault();
        var item = order?.Items.FirstOrDefault(i => i.CustomOrderId == customOrderId);
        return item?.LineTotal ?? info?.LatestQuotePrice ?? 0m;
    }
}

/// <summary>
/// OrderStatusChanged → müşteri: hazır ürünlerin durumu (Shipped, Delivered, Cancelled). Together siparişinde özel
/// dikimle birlikte kargolanınca (WithCustomOrder) ayrı e-posta gitmez; özel siparişin kargo e-postası bütün kalemleri yazar.
/// </summary>
internal sealed class OrderStatusChangedEmailHandler(
    IUserContactLookup userContactLookup,
    INotificationSettings settings,
    NotificationMailer mailer,
    IAppLogger<OrderStatusChangedEmailHandler> logger) : IDomainEventHandler<OrderStatusChanged>
{
    public async Task Handle(OrderStatusChanged e, CancellationToken cancellationToken)
    {
        if (e.WithCustomOrder || e.ToStatus is not (OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Cancelled))
        {
            return;
        }

        try
        {
            var customer = await userContactLookup.GetByIdAsync(e.UserId, cancellationToken);
            var greeting = $"Merhaba {customer?.FullName ?? string.Empty},";
            var subject = $"Hazır ürünlerinizin durumu: {e.OrderNo}";
            var (paragraph, rows) = e.ToStatus switch
            {
                OrderStatus.Shipped => ("Hazır ürünleriniz kargoya verildi.",
                    new List<(string, string)> { ("Sipariş no", e.OrderNo), ("Durum", "Kargoda"), ("Kargo takip no", e.TrackingNo ?? "-") }),
                OrderStatus.Delivered => ("Hazır ürünleriniz teslim edildi.",
                    new List<(string, string)> { ("Sipariş no", e.OrderNo), ("Durum", "Teslim edildi") }),
                _ => ("Siparişinizdeki hazır ürünler iptal edildi. İptal edilen kısmın ödemesi iade edildi.",
                    new List<(string, string)>
                    {
                        ("Sipariş no", e.OrderNo),
                        ("Durum", "İptal"),
                        ("İade tutarı", CustomOrderEmailTemplates.FormatTry(e.RefundedAmount ?? 0m))
                    })
            };

            var content = CustomOrderEmailTemplates.Build(
                subject,
                subject,
                [greeting, paragraph],
                rows,
                null,
                "Siparişimi görüntüle",
                NotificationLinks.CustomerOrder(settings, e.OrderId));
            await mailer.TrySendAsync(customer?.Email ?? string.Empty, content, e.OrderNo, $"sipariş {e.ToStatus}", cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sipariş durum e-postası hazırlanamadı. OrderNo: {OrderNo}", e.OrderNo);
        }
    }
}
