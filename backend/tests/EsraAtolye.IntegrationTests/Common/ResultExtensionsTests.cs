using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.IntegrationTests.Common;

// Result → HTTP eşlemesi; HTTP sunucusu olmadan ToProblem doğrudan çağrılır.
public sealed class ResultExtensionsTests
{
    public static TheoryData<ErrorType, int, string> ErrorTypeMappings => new()
    {
        { ErrorType.Validation, StatusCodes.Status400BadRequest, "Doğrulama hatası" },
        { ErrorType.NotFound, StatusCodes.Status404NotFound, "Bulunamadı" },
        { ErrorType.Conflict, StatusCodes.Status409Conflict, "Çakışma" },
        { ErrorType.Unauthorized, StatusCodes.Status401Unauthorized, "Giriş gerekli" },
        { ErrorType.Forbidden, StatusCodes.Status403Forbidden, "Yetkisiz işlem" },
        { ErrorType.Unavailable, StatusCodes.Status503ServiceUnavailable, "Hizmet kullanılamıyor" }
    };

    private static (ObjectResult Result, ProblemDetails Problem) Map(Error error)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(error.ToProblem());
        var problem = Assert.IsAssignableFrom<ProblemDetails>(objectResult.Value);
        return (objectResult, problem);
    }

    [Theory]
    [MemberData(nameof(ErrorTypeMappings))]
    public void ToProblem_maps_error_type_to_status_title_and_code(ErrorType type, int expectedStatus, string expectedTitle)
    {
        var error = new Error("Common.Test", "Türkçe hata mesajı.", type);

        var (result, problem) = Map(error);

        Assert.Equal(expectedStatus, result.StatusCode);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Type));
        Assert.Equal("Common.Test", problem.Extensions["code"]);
        Assert.Contains("application/problem+json", result.ContentTypes);
    }

    [Theory]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Unavailable)]
    public void ToProblem_uses_error_message_as_detail_for_non_validation_errors(ErrorType type)
    {
        var (_, problem) = Map(new Error("Identity.Test", "Bu e-posta zaten kayıtlı.", type));

        Assert.Equal("Bu e-posta zaten kayıtlı.", problem.Detail);
    }

    [Fact]
    public void ToProblem_uses_error_message_as_detail_for_single_validation_error()
    {
        var (result, problem) = Map(CatalogErrors.ImageTooLarge);

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        Assert.Equal("Doğrulama hatası", problem.Title);
        Assert.Equal(CatalogErrors.ImageTooLarge.Message, problem.Detail);
        Assert.Equal("Catalog.ImageTooLarge", problem.Extensions["code"]);
    }

    [Fact]
    public void ToProblem_keeps_default_detail_for_ValidationError()
    {
        var error = new ValidationError(new Dictionary<string, string[]>
        {
            ["File"] = ["Görsel dosyası zorunludur."]
        });

        var (result, problem) = Map(error);

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        Assert.Equal("Gönderilen bilgilerde hata var.", problem.Detail);
    }

    [Fact]
    public void ToProblem_maps_unknown_error_type_to_500()
    {
        var (result, problem) = Map(new Error("Common.Unknown", "Bilinmeyen.", (ErrorType)99));

        Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
        Assert.Equal("Sunucu hatası", problem.Title);
        Assert.Equal("Common.Unknown", problem.Extensions["code"]);
    }

    [Fact]
    public void ToProblem_returns_validation_problem_with_camel_case_turkish_errors()
    {
        var error = new ValidationError(new Dictionary<string, string[]>
        {
            ["Password"] = ["Şifre en az 8 karakter olmalı.", "Şifre en az bir rakam içermelidir."],
            ["FullName"] = ["Ad soyad zorunludur."]
        });

        var (result, problem) = Map(error);

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        var validationProblem = Assert.IsType<HttpValidationProblemDetails>(problem);
        Assert.Equal("Gönderilen bilgilerde hata var.", validationProblem.Detail);
        Assert.Equal("Common.Validation", validationProblem.Extensions["code"]);
        Assert.Equal(["password", "fullName"], validationProblem.Errors.Keys);
        Assert.Equal(
            ["Şifre en az 8 karakter olmalı.", "Şifre en az bir rakam içermelidir."],
            validationProblem.Errors["password"]);
        Assert.Equal(["Ad soyad zorunludur."], validationProblem.Errors["fullName"]);
    }

    [Fact]
    public void ToProblem_throws_ArgumentNullException_for_null_error()
    {
        Assert.Throws<ArgumentNullException>(() => ((Error)null!).ToProblem());
    }

    [Fact]
    public void ToActionResult_returns_NoContent_for_success_and_problem_for_failure()
    {
        Assert.IsType<NoContentResult>(Result.Success().ToActionResult());

        var failure = Result.Failure(Error.NotFound("Catalog.ProductNotFound", "Ürün bulunamadı."));
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(failure.ToActionResult());
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
    }

    [Fact]
    public void Generic_ToActionResult_returns_Ok_with_value_or_custom_success_result()
    {
        var ok = Assert.IsType<OkObjectResult>(Result.Success(42).ToActionResult());
        Assert.Equal(42, ok.Value);

        var created = Result.Success("kumaş").ToActionResult(v => new CreatedResult("/x", v));
        Assert.IsType<CreatedResult>(created);
    }
}
