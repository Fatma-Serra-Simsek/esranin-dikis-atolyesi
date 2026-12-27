using System.Globalization;
using System.Net;
using System.Text;

namespace EsraAtolye.Application.Notifications;

/// <summary>
/// G7 bildirim e-postaları (g7-05). Bütün değişken metinler HTML kodlanır (g5-07 kuralı); şablonlar Türkçe,
/// HTML ve düz metin. E-posta adresi ve teslimat adresi loglanmaz.
/// </summary>
internal static class CustomOrderEmailTemplates
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly TimeZoneInfo Istanbul = ResolveIstanbul();

    public static string FormatTry(decimal amount) => $"{amount.ToString("N2", TrCulture)} TL";

    public static string FormatDateTime(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Istanbul).ToString("d MMMM yyyy HH:mm", TrCulture);

    /// <summary>Basit e-posta: başlık, paragraflar, satırlar (etiket: değer) ve bir bağlantı.</summary>
    public static EmailContent Build(
        string subject,
        string heading,
        IReadOnlyList<string> paragraphs,
        IReadOnlyList<(string Label, string Value)> rows,
        IReadOnlyList<string>? listItems,
        string linkText,
        string linkUrl)
    {
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"tr\"><body style=\"font-family:sans-serif;color:#222;\">");
        html.Append($"<h2>{Encode(heading)}</h2>");
        foreach (var paragraph in paragraphs)
        {
            html.Append($"<p>{Encode(paragraph)}</p>");
        }

        if (rows.Count > 0)
        {
            html.Append("<p>");
            html.Append(string.Join("<br/>", rows.Select(r => $"<strong>{Encode(r.Label)}:</strong> {Encode(r.Value)}")));
            html.Append("</p>");
        }

        if (listItems is { Count: > 0 })
        {
            html.Append("<ul>");
            foreach (var item in listItems)
            {
                html.Append($"<li>{Encode(item)}</li>");
            }

            html.Append("</ul>");
        }

        html.Append($"<p><a href=\"{Encode(linkUrl)}\">{Encode(linkText)}</a></p>");
        html.Append("</body></html>");

        var text = new StringBuilder();
        text.AppendLine(heading);
        text.AppendLine();
        foreach (var paragraph in paragraphs)
        {
            text.AppendLine(paragraph);
        }

        foreach (var (label, value) in rows)
        {
            text.AppendLine($"{label}: {value}");
        }

        if (listItems is { Count: > 0 })
        {
            text.AppendLine();
            foreach (var item in listItems)
            {
                text.AppendLine($"- {item}");
            }
        }

        text.AppendLine();
        text.AppendLine($"{linkText}: {linkUrl}");

        return new EmailContent(subject, html.ToString(), text.ToString());
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static TimeZoneInfo ResolveIstanbul()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "Türkiye", "Türkiye");
        }
    }
}
