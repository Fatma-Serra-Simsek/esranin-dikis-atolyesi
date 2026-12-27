using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Common;

public static class ResultExtensions
{
    public static IActionResult ToActionResult(this Result result, Func<IActionResult>? onSuccess = null) =>
        result.IsSuccess ? onSuccess?.Invoke() ?? new NoContentResult() : result.Error.ToProblem();

    public static IActionResult ToActionResult<T>(this Result<T> result, Func<T, IActionResult>? onSuccess = null) =>
        result.IsSuccess
            ? onSuccess?.Invoke(result.Value) ?? new OkObjectResult(result.Value)
            : result.Error.ToProblem();

    public static IActionResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var (status, type, title, defaultDetail) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest,
                "https://tools.ietf.org/html/rfc9110#section-15.5.1", "Doğrulama hatası",
                "Gönderilen bilgilerde hata var."),
            ErrorType.NotFound => (StatusCodes.Status404NotFound,
                "https://tools.ietf.org/html/rfc9110#section-15.5.5", "Bulunamadı",
                "İstenen kayıt bulunamadı."),
            ErrorType.Conflict => (StatusCodes.Status409Conflict,
                "https://tools.ietf.org/html/rfc9110#section-15.5.10", "Çakışma",
                "İstek mevcut durumla çakışıyor."),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized,
                "https://tools.ietf.org/html/rfc9110#section-15.5.2", "Giriş gerekli",
                "Bu işlem için giriş yapmalısınız."),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden,
                "https://tools.ietf.org/html/rfc9110#section-15.5.4", "Yetkisiz işlem",
                "Bu işlem için yetkiniz yok."),
            ErrorType.Unavailable => (StatusCodes.Status503ServiceUnavailable,
                "https://tools.ietf.org/html/rfc9110#section-15.6.4", "Hizmet kullanılamıyor",
                "Bu hizmet şu an kullanılamıyor."),
            _ => (StatusCodes.Status500InternalServerError,
                "https://tools.ietf.org/html/rfc9110#section-15.6.1", "Sunucu hatası",
                "Beklenmeyen bir hata oluştu.")
        };

        ProblemDetails problem;
        if (error is ValidationError validationError)
        {
            problem = new HttpValidationProblemDetails(
                validationError.Errors.ToDictionary(e => ToCamelCase(e.Key), e => e.Value));
        }
        else
        {
            problem = new ProblemDetails();
        }

        problem.Type = type;
        problem.Title = title;
        problem.Status = status;
        problem.Detail = error is ValidationError || string.IsNullOrWhiteSpace(error.Message)
            ? defaultDetail
            : error.Message;
        problem.Extensions["code"] = error.Code;

        return new ProblemObjectResult(problem);
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : string.Concat(char.ToLowerInvariant(name[0]).ToString(), name.AsSpan(1));

    private sealed class ProblemObjectResult : ObjectResult
    {
        public ProblemObjectResult(ProblemDetails problem) : base(problem)
        {
            StatusCode = problem.Status;
            ContentTypes.Add("application/problem+json");
        }

        public override Task ExecuteResultAsync(ActionContext context)
        {
            var problem = (ProblemDetails)Value!;
            problem.Extensions["traceId"] = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
            return base.ExecuteResultAsync(context);
        }
    }
}
