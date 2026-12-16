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
