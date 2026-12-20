using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Tasarımın alan bazındaki hataları (anahtarlar istek alanlarıyla aynı: templateId, fabricId, optionIds,
/// measurements.&lt;kod&gt;). Domain, Application'daki ValidationError'ı göremediği için hatalar burada toplanır;
/// Application katmanı ValidationError'a çevirir.
/// </summary>
public sealed record DesignValidationError : Error
{
    public DesignValidationError(IReadOnlyDictionary<string, string[]> errors)
        : base(CommonErrors.Validation.Code, CommonErrors.Validation.Message, ErrorType.Validation)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
