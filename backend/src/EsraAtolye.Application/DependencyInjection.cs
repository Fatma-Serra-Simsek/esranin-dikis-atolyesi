using System.Reflection;
using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Application.Ordering.Checkout;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Application.Ordering.Refunds;
using EsraAtolye.Application.Ordering.Workshop;
using EsraAtolye.Application.Payments;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Measurement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.Application;

public static class DependencyInjection
{
    private static readonly Type[] HandlerInterfaces =
    [
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
        typeof(IDomainEventHandler<>)
    ];

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IShippingFeeCalculator, ShippingFeeCalculator>();
        services.AddScoped<CartResponseBuilder>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IPaymentRefundService, PaymentRefundService>();
        services.AddScoped<IOrderItemRefund, OrderItemRefund>();
        services.AddScoped<CustomOrderWaitRule>();
        services.AddScoped<EsraAtolye.Application.Notifications.NotificationMailer>();
        services.AddScoped<ICustomOrderCartInfo, CustomOrderCartInfo>();
        services.AddScoped<ICustomOrderPayment, CustomOrderPayment>();
        services.AddScoped<CheckoutFacade>();
        services.AddScoped<IPaymentOutcomeHandler, OrderingPaymentOutcomeHandler>();
        services.AddSingleton<IMeasurementValidationStrategy, SkirtMeasurementValidationStrategy>();
        services.AddSingleton<IMeasurementValidationStrategy, DressMeasurementValidationStrategy>();
        services.AddSingleton<IMeasurementValidationStrategy, ShirtMeasurementValidationStrategy>();
        services.AddSingleton<IMeasurementValidator, MeasurementValidator>();
        services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Scoped, includeInternalTypes: true);
        RegisterHandlers(services, assembly);

        return services;
    }

    // Komut/sorgu/olay işleyicilerini derlemeden tarayıp kaydeder (Scrutor kullanılmaz).
    public static IServiceCollection AddHandlersFromAssembly(this IServiceCollection services, Assembly assembly)
    {
        RegisterHandlers(services, assembly);
        return services;
    }

    private static void RegisterHandlers(IServiceCollection services, Assembly assembly)
    {
        var implementations = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var implementation in implementations)
        {
            foreach (var serviceType in implementation.GetInterfaces()
                         .Where(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition())))
            {
                services.AddScoped(serviceType, implementation);
            }
        }
    }
}
