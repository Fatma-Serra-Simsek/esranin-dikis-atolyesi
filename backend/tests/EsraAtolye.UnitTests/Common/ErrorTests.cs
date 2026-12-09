using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Common;

public sealed class ErrorTests
{
    [Fact]
    public void None_has_empty_code_message_and_None_type()
    {
        Assert.Equal(string.Empty, Error.None.Code);
        Assert.Equal(string.Empty, Error.None.Message);
        Assert.Equal(ErrorType.None, Error.None.Type);
        Assert.Equal(0, (int)ErrorType.None);
    }

    [Fact]
    public void Factory_methods_create_errors_with_expected_type()
    {
        var validation = Error.Validation("Catalog.InvalidPrice", "Fiyat geçersiz.");
        var notFound = Error.NotFound("Catalog.ProductNotFound", "Ürün bulunamadı.");
        var conflict = Error.Conflict("Identity.EmailAlreadyExists", "Bu e-posta zaten kayıtlı.");
        var unauthorized = Error.Unauthorized("Identity.InvalidCredentials", "Giriş bilgileri hatalı.");
        var forbidden = Error.Forbidden("Identity.Forbidden", "Bu işlem için yetkiniz yok.");

        Assert.Equal(ErrorType.Validation, validation.Type);
        Assert.Equal(ErrorType.NotFound, notFound.Type);
        Assert.Equal(ErrorType.Conflict, conflict.Type);
        Assert.Equal(ErrorType.Unauthorized, unauthorized.Type);
        Assert.Equal(ErrorType.Forbidden, forbidden.Type);
    }

    [Theory]
    [InlineData(null, "Mesaj")]
    [InlineData("", "Mesaj")]
    [InlineData("   ", "Mesaj")]
    [InlineData("Common.Test", null)]
    [InlineData("Common.Test", "")]
    [InlineData("Common.Test", "   ")]
    public void Factory_methods_throw_when_code_or_message_is_blank(string? code, string? message)
    {
        Assert.ThrowsAny<ArgumentException>(() => Error.Validation(code!, message!));
    }

    [Fact]
    public void CommonErrors_Validation_has_expected_values()
    {
        Assert.Equal("Common.Validation", CommonErrors.Validation.Code);
        Assert.Equal("Bir veya daha fazla alan geçersiz.", CommonErrors.Validation.Message);
        Assert.Equal(ErrorType.Validation, CommonErrors.Validation.Type);
    }
}
