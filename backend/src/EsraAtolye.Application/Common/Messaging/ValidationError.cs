using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Common.Messaging;

/// <summary>Doğrulama hatası; alan adı → Türkçe mesaj listesi taşır.</summary>
public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyDictionary<string, string[]> errors)
        : base(CommonErrors.Validation.Code, CommonErrors.Validation.Message, ErrorType.Validation)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
