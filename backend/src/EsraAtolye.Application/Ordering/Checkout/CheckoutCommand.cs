using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Checkout;

public sealed record CheckoutCommand(
    Guid UserId,
    Guid AddressId,
    string? ShippingMode,
    string ClientIp) : ICommand<Result<PaymentStartResult>>;

internal sealed class CheckoutCommandValidator : AbstractValidator<CheckoutCommand>
{
    public CheckoutCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.AddressId)
            .NotEmpty().WithMessage("Teslimat adresi seçilmelidir.");
        RuleFor(x => x.ShippingMode)
            .Must(mode => string.IsNullOrWhiteSpace(mode)
                          || Enum.TryParse<ShippingMode>(mode.Trim(), ignoreCase: true, out _))
            .WithMessage("Geçersiz gönderim türü. Together veya Separate olmalıdır.");
    }
}

internal sealed class CheckoutCommandHandler(CheckoutFacade checkoutFacade)
    : ICommandHandler<CheckoutCommand, Result<PaymentStartResult>>
{
    public Task<Result<PaymentStartResult>> Handle(
        CheckoutCommand command,
        CancellationToken cancellationToken)
    {
        ShippingMode? parsedMode = !string.IsNullOrWhiteSpace(command.ShippingMode)
            && Enum.TryParse<ShippingMode>(command.ShippingMode.Trim(), ignoreCase: true, out var mode)
            ? mode
            : null;

        return checkoutFacade.CheckoutAsync(
            command.UserId,
            command.AddressId,
            parsedMode,
            command.ClientIp,
            cancellationToken);
    }
}
