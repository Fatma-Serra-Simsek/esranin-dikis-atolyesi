using System.Text;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

/// <summary>URL'de kullanılan kısa ad: yalnızca küçük harf (a-z), rakam ve tire.</summary>
public sealed record Slug
{
    private Slug(string value) => Value = value;

    public string Value { get; }

    public static Result<Slug> Create(string? value)
    {
        if (string.IsNullOrEmpty(value) || !value.All(IsAllowed))
        {
            return Result.Failure<Slug>(CatalogErrors.InvalidSlug);
        }

        return Result.Success(new Slug(value));
    }

    /// <summary>Verilen addan Türkçe karakterleri dönüştürerek URL kısa adı üretir.</summary>
    public static Result<Slug> FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Slug>(CatalogErrors.InvalidSlug);
        }

        var builder = new StringBuilder(name.Length);
        var previousDash = true;

        foreach (var ch in name.Trim())
        {
            var mapped = ch switch
            {
                'ç' or 'Ç' => 'c',
                'ğ' or 'Ğ' => 'g',
                'ı' or 'I' or 'İ' or 'i' => 'i',
                'ö' or 'Ö' => 'o',
                'ş' or 'Ş' => 's',
                'ü' or 'Ü' => 'u',
                _ => char.ToLowerInvariant(ch)
            };

            if (mapped is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                builder.Append(mapped);
                previousDash = false;
            }
            else if (!previousDash)
            {
                builder.Append('-');
                previousDash = true;
            }
        }

        var normalized = builder.ToString().Trim('-');
        return Create(normalized);
    }

    /// <summary>Veritabanından okunan, daha önce doğrulanmış değeri geri yükler (kalıcılık katmanı içindir).</summary>
    public static Slug Restore(string value)
    {
        var result = Create(value);
        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Veritabanındaki slug geçersiz: '{value}'.");
    }

    public override string ToString() => Value;

    private static bool IsAllowed(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
}
