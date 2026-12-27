using System.Globalization;
using System.Net;
using System.Text;
using EsraAtolye.Application.Ordering.Orders;

namespace EsraAtolye.Application.Notifications;

internal sealed record EmailContent(string Subject, string HtmlBody, string TextBody);

internal static class OrderEmailTemplates
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static EmailContent BuildCustomerOrderConfirmation(
        OrderDetailDto order,
        string customerName,
        string frontendBaseUrl)
    {
        var subject = $"Siparişiniz alındı: {order.OrderNo}";
        var orderUrl = $"{frontendBaseUrl.TrimEnd('/')}/siparislerim/{order.Id}";

        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"tr\"><body style=\"font-family:sans-serif;color:#222;\">");
        html.Append($"<h2>Siparişiniz alındı ({Encode(order.OrderNo)})</h2>");
        html.Append($"<p>Merhaba {Encode(customerName)}, siparişiniz başarıyla alındı.</p>");
        html.Append("<table style=\"border-collapse:collapse;width:100%;max-width:600px;\">");
        html.Append("<thead><tr><th align=\"left\">Ürün</th><th align=\"left\">Beden</th><th align=\"right\">Adet</th><th align=\"right\">Tutar</th></tr></thead><tbody>");
        foreach (var item in order.Items)
        {
            var sizeText = string.IsNullOrWhiteSpace(item.Size) ? "-" : item.Size;
            html.Append("<tr>");
            html.Append($"<td>{Encode(item.ProductName)}</td>");
            html.Append($"<td>{Encode(sizeText)}</td>");
            html.Append($"<td align=\"right\">{item.Quantity}</td>");
            html.Append($"<td align=\"right\">{Encode(FormatTry(item.LineTotal))}</td>");
            html.Append("</tr>");
        }

        html.Append("</tbody></table>");
        html.Append($"<p><strong>Ara Toplam:</strong> {Encode(FormatTry(order.Subtotal))}<br/>");
        html.Append($"<strong>Kargo:</strong> {Encode(FormatTry(order.ShippingFee))}<br/>");
        html.Append($"<strong>Genel Toplam:</strong> {Encode(FormatTry(order.Total))}</p>");
        if (ShippingModeText(order) is { } modeText)
        {
            html.Append($"<p><strong>Gönderim:</strong> {Encode(modeText)}</p>");
        }

        var addr = order.ShippingAddress;
        html.Append("<h3>Teslimat Adresi</h3>");
        html.Append($"<p>{Encode(addr.FullName)}<br/>{Encode(addr.Phone)}<br/>{Encode(addr.AddressLine)}<br/>{Encode(addr.District)} / {Encode(addr.City)}</p>");
        html.Append($"<p><a href=\"{Encode(orderUrl)}\">Siparişimi Görüntüle</a></p>");
        html.Append("</body></html>");

        var text = new StringBuilder();
        text.AppendLine($"Merhaba {customerName},");
        text.AppendLine($"Siparişiniz başarıyla alındı. Sipariş No: {order.OrderNo}");
        text.AppendLine();
        text.AppendLine("Ürünler:");
        foreach (var item in order.Items)
        {
            var sizePart = string.IsNullOrWhiteSpace(item.Size) ? string.Empty : $" ({item.Size})";
            text.AppendLine($"- {item.ProductName}{sizePart} x {item.Quantity}: {FormatTry(item.LineTotal)}");
        }

        text.AppendLine();
        text.AppendLine($"Ara Toplam: {FormatTry(order.Subtotal)}");
        text.AppendLine($"Kargo: {FormatTry(order.ShippingFee)}");
        text.AppendLine($"Genel Toplam: {FormatTry(order.Total)}");
        if (ShippingModeText(order) is { } modeTextPlain)
        {
            text.AppendLine($"Gönderim: {modeTextPlain}");
        }
        text.AppendLine();
        text.AppendLine("Teslimat Adresi:");
        text.AppendLine(addr.FullName);
        text.AppendLine(addr.Phone);
        text.AppendLine(addr.AddressLine);
        text.AppendLine($"{addr.District} / {addr.City}");
        text.AppendLine();
        text.AppendLine($"Sipariş detayı: {orderUrl}");

        return new EmailContent(subject, html.ToString(), text.ToString());
    }

    public static EmailContent BuildWorkshopNewOrderNotification(
        OrderDetailDto order,
        string customerName,
        string frontendBaseUrl)
    {
        var subject = $"Yeni sipariş: {order.OrderNo}";
        var panelUrl = $"{frontendBaseUrl.TrimEnd('/')}/panel/siparisler";

        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"tr\"><body style=\"font-family:sans-serif;color:#222;\">");
        html.Append($"<h2>Yeni sipariş: {Encode(order.OrderNo)}</h2>");
        html.Append($"<p><strong>Müşteri:</strong> {Encode(customerName)}</p>");
        html.Append("<ul>");
        foreach (var item in order.Items)
        {
            var sizePart = string.IsNullOrWhiteSpace(item.Size) ? string.Empty : $" ({item.Size})";
            html.Append($"<li>{Encode(item.ProductName)}{Encode(sizePart)} x {item.Quantity} — {Encode(FormatTry(item.LineTotal))}</li>");
        }

        html.Append("</ul>");
        html.Append($"<p><strong>Toplam:</strong> {Encode(FormatTry(order.Total))}</p>");
        html.Append($"<p><a href=\"{Encode(panelUrl)}\">Esra Paneline Git</a></p>");
        html.Append("</body></html>");

        var text = new StringBuilder();
        text.AppendLine($"Yeni sipariş alındı: {order.OrderNo}");
        text.AppendLine($"Müşteri: {customerName}");
        text.AppendLine();
        text.AppendLine("Ürünler:");
        foreach (var item in order.Items)
        {
            var sizePart = string.IsNullOrWhiteSpace(item.Size) ? string.Empty : $" ({item.Size})";
            text.AppendLine($"- {item.ProductName}{sizePart} x {item.Quantity}: {FormatTry(item.LineTotal)}");
        }

        text.AppendLine();
        text.AppendLine($"Toplam: {FormatTry(order.Total)}");
        text.AppendLine($"Esra paneli: {panelUrl}");

        return new EmailContent(subject, html.ToString(), text.ToString());
    }

    /// <summary>Siparişte hem hazır ürün hem özel dikim varsa seçilen gönderim türü (g7-05).</summary>
    private static string? ShippingModeText(OrderDetailDto order)
    {
        var hasCustom = order.Items.Any(i => i.Kind == EsraAtolye.Domain.Ordering.OrderItemKind.CustomOrder);
        var hasProduct = order.Items.Any(i => i.Kind == EsraAtolye.Domain.Ordering.OrderItemKind.Product);
        if (!hasCustom || !hasProduct)
        {
            return null;
        }

        return order.ShippingMode == EsraAtolye.Domain.Ordering.ShippingMode.Separate
            ? "Hazır ürünler önce gelsin (iki ayrı kargo)"
            : "Hepsi birlikte gelsin (hazır ürünler özel dikimle birlikte gönderilir)";
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string FormatTry(decimal amount) => $"{amount.ToString("N2", TrCulture)} TL";
}
