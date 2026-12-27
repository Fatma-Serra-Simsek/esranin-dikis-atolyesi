namespace EsraAtolye.Domain.Common;

public record Error(string Code, string Message, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);

    public static Error Validation(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.Validation);

    public static Error NotFound(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.NotFound);

    public static Error Conflict(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.Conflict);

    public static Error Unauthorized(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.Unauthorized);

    public static Error Forbidden(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.Forbidden);

    /// <summary>Hizmet geçici olarak kapalı (503), ör. asistan kapatılmışsa.</summary>
    public static Error Unavailable(string code, string message) =>
        new(Guard.AgainstNullOrEmpty(code), Guard.AgainstNullOrEmpty(message), ErrorType.Unavailable);
}
