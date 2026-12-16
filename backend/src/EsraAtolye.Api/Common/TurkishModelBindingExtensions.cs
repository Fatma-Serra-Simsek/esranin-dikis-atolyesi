using System.Diagnostics;
using EsraAtolye.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Common;

public static class TurkishModelBindingExtensions
{
    public static void ConfigureTurkishModelBinding(this MvcOptions options)
    {
        var provider = options.ModelBindingMessageProvider;
        provider.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri '{field}' alanı için geçersiz.");
        provider.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
        provider.SetValueMustBeANumberAccessor(field => $"'{field}' alanı geçerli bir sayı olmalı.");
        provider.SetValueMustNotBeNullAccessor(value => $"'{value}' değeri geçersiz.");
        provider.SetMissingBindRequiredValueAccessor(field => $"'{field}' alanı zorunludur.");
        provider.SetMissingKeyOrValueAccessor(() => "Bir değer girilmelidir.");
        provider.SetUnknownValueIsInvalidAccessor(field => $"'{field}' alanı için geçersiz değer.");
        provider.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
        provider.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
        provider.SetNonPropertyValueMustBeANumberAccessor(() => "Değer geçerli bir sayı olmalı.");
    }

    public static void ConfigureTurkishValidationProblemDetails(this ApiBehaviorOptions options)
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => ToCamelCase(entry.Key),
                    entry => entry.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Girilen değer geçersiz." : e.ErrorMessage)
                        .Distinct()
                        .ToArray());

            var problem = new HttpValidationProblemDetails(errors)
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Title = "Doğrulama hatası",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Gönderilen bilgilerde hata var."
            };
            problem.Extensions["code"] = CommonErrors.Validation.Code;
            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

            return new BadRequestObjectResult(problem)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : string.Concat(char.ToLowerInvariant(name[0]).ToString(), name.AsSpan(1));
}
