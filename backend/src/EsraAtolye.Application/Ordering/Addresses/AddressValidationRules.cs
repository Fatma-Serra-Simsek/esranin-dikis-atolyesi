using System.Text.RegularExpressions;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Addresses;

internal static partial class AddressValidationRules
{
    [GeneratedRegex(@"^[0-9 +]+$")]
    private static partial Regex AllowedPhoneCharsRegex();

    public static IRuleBuilderOptions<T, string> ApplyTitleRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Adres başlığı zorunludur.")
            .MaximumLength(30).WithMessage("Adres başlığı en fazla 30 karakter olabilir.");

    public static IRuleBuilderOptions<T, string> ApplyFullNameRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Ad soyad zorunludur.")
            .MaximumLength(100).WithMessage("Ad soyad en fazla 100 karakter olabilir.");

    public static IRuleBuilderOptions<T, string> ApplyPhoneRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Telefon numarası zorunludur.")
            .MaximumLength(30).WithMessage("Telefon numarası en fazla 30 karakter olabilir.")
            .Must(phone => !string.IsNullOrWhiteSpace(phone) && AllowedPhoneCharsRegex().IsMatch(phone.Trim()))
            .WithMessage("Telefon numarası yalnızca rakam, boşluk ve + içerebilir.")
            .Must(phone => !string.IsNullOrWhiteSpace(phone) && phone.Count(char.IsDigit) >= 10)
            .WithMessage("Telefon numarası en az 10 rakam içermelidir.");

    public static IRuleBuilderOptions<T, string> ApplyCityRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("İl zorunludur.")
            .MaximumLength(50).WithMessage("İl en fazla 50 karakter olabilir.");

    public static IRuleBuilderOptions<T, string> ApplyDistrictRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("İlçe zorunludur.")
            .MaximumLength(50).WithMessage("İlçe en fazla 50 karakter olabilir.");

    public static IRuleBuilderOptions<T, string> ApplyAddressLineRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Açık adres zorunludur.")
            .MaximumLength(250).WithMessage("Açık adres en fazla 250 karakter olabilir.");
}
