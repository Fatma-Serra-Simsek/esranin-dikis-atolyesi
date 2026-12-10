using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity;

public static class IdentityErrors
{
    /// <summary>Token geçerli ama kullanıcı yok ya da token'da kullanıcı kimliği okunamıyor. Sözleşmeye göre 401.</summary>
    public static readonly Error InvalidSession =
        Error.Unauthorized("Identity.InvalidSession", "Oturumunuz geçersiz. Lütfen tekrar giriş yapın.");
}
