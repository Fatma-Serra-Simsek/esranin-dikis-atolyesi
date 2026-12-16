using FluentValidation;

namespace EsraAtolye.Application.Common.Paging;

/// <summary>Listeleme sorguları için ortak sayfa parametresi kuralları (sözleşme: page ≥ 1, pageSize 1–48, varsayılan 24).</summary>
public static class PagingRules
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 24;
    public const int MaxPageSize = 48;

    public static IRuleBuilderOptions<T, int> MustBeValidPage<T>(this IRuleBuilder<T, int> ruleBuilder) =>
        ruleBuilder
            .GreaterThanOrEqualTo(1)
            .WithMessage("Sayfa numarası 1 veya daha büyük olmalı.");

    public static IRuleBuilderOptions<T, int> MustBeValidPageSize<T>(this IRuleBuilder<T, int> ruleBuilder) =>
        ruleBuilder
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage($"Sayfa boyutu 1 ile {MaxPageSize} arasında olmalı.");
}
