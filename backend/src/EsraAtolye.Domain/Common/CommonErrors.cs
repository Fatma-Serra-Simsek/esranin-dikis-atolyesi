namespace EsraAtolye.Domain.Common;

public static class CommonErrors
{
    public static readonly Error Validation = Error.Validation(
        "Common.Validation",
        "Bir veya daha fazla alan geçersiz.");
}
