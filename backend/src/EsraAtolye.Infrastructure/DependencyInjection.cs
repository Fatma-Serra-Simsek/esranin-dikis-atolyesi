using EsraAtolye.Application.Assistant;
using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Application.Notifications;
using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Application.Payments;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Application.Tailoring.Templates;
using EsraAtolye.Infrastructure.Assistant;
using EsraAtolye.Infrastructure.Cart;
using EsraAtolye.Infrastructure.Catalog;
using EsraAtolye.Infrastructure.Catalog.Seed;
using EsraAtolye.Infrastructure.Common.Logging;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Common.Storage;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.Infrastructure.Measurement;
using EsraAtolye.Infrastructure.Notifications;
using EsraAtolye.Infrastructure.Ordering;
using EsraAtolye.Infrastructure.Payments;
using EsraAtolye.Infrastructure.Tailoring;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string? contentRootPath = null,
        bool allowFakePayments = false,
        bool isTesting = false)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:Default tanımlı değil. Değeri dotnet user-secrets ile girin (backend/README.md).");
            }

            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
        });

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireDigit = true;
            options.Password.RequireNonAlphanumeric = false;

            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = false;

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddRoles<ApplicationRole>()
        .AddEntityFrameworkStores<AppDbContext>();

        var resolvedContentRoot = contentRootPath ?? Directory.GetCurrentDirectory();

        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(typeof(IAppLogger<>), typeof(MicrosoftAppLogger<>));
        services.AddSingleton<ICatalogCache, CatalogCache>();
        services.AddSingleton<IFileStorage>(sp => new LocalFileStorage(
            CatalogSeeder.ResolveStorageRoot(sp.GetRequiredService<IConfiguration>(), resolvedContentRoot)));
        services.AddSingleton<IImageProcessor, SkiaSharpImageProcessor>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUserContactLookup, UserContactLookup>();
        services.AddScoped<IProductQueries, ProductQueries>();
        services.AddScoped<IProductVariantLookup, ProductVariantLookup>();
        services.AddScoped<ICatalogStock, CatalogStock>();
        services.AddOptions<LowStockOptions>()
            .Bind(configuration.GetSection(LowStockOptions.SectionName))
            .Validate(o => o.SizeQuantity >= 0, "Workshop:LowStock:SizeQuantity 0 veya daha büyük olmalıdır.")
            .Validate(o => o.FabricMeters >= 0m, "Workshop:LowStock:FabricMeters 0 veya daha büyük olmalıdır.")
            .ValidateOnStart();
        services.AddScoped<ICatalogStockSummary, CatalogStockSummary>();
        services.AddScoped<IFabricQueries, FabricQueries>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICartReader, CartStore>();
        services.AddScoped<ICartWriter, CartStore>();
        services.AddSingleton<IGuestTokenGenerator, GuestTokenGenerator>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IOrderReader, OrderReader>();
        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        services.AddScoped<ITemplateQueries, TemplateQueries>();
        services.AddScoped<IMeasurementProfileRepository, MeasurementProfileRepository>();
        services.AddScoped<IFabricLookup, FabricLookup>();
        services.AddScoped<IGarmentTemplateRepository, GarmentTemplateRepository>();
        services.AddScoped<ICustomDesignRepository, CustomDesignRepository>();
        services.AddScoped<ICustomOrderRepository, CustomOrderRepository>();
        services.AddScoped<ICustomOrderQueries, CustomOrderQueries>();
        services.AddScoped<ICustomOrderCounts, CustomOrderCounts>();
        services.AddScoped<ICustomOrderNumberGenerator, CustomOrderNumberGenerator>();
        services.AddOptions<QuoteOptions>()
            .Bind(configuration.GetSection(QuoteOptions.SectionName))
            .Validate(o => o.QuoteValidityDays is >= 1 and <= 30, "Tailoring:QuoteValidityDays 1 ile 30 arasında olmalıdır.")
            .ValidateOnStart();
        services.AddSingleton<IQuoteSettings, ConfigurationQuoteSettings>();
        services.AddScoped<IFaqReader, FaqReader>();
        services.AddOptions<AssistantOptions>()
            .Bind(configuration.GetSection(AssistantOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "Assistant:BaseUrl geçerli bir adres olmalıdır.")
            .Validate(o => o.FirstChunkTimeoutSeconds is >= 1 and <= 60, "Assistant:FirstChunkTimeoutSeconds 1 ile 60 arasında olmalıdır.")
            .Validate(o => o.RateLimit.PermitLimit >= 1 && o.RateLimit.WindowSeconds >= 1, "Assistant:RateLimit değerleri 1 veya daha büyük olmalıdır.")
            .ValidateOnStart();
        services.AddSingleton<IAssistantSettings, ConfigurationAssistantSettings>();
        services.AddScoped(typeof(IRepository<,>), typeof(EfRepository<,>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddOptions<ShippingOptions>()
            .Bind(configuration.GetSection(ShippingOptions.SectionName))
            .Validate(o => o.Fee >= 0m, "Shipping:Fee 0 veya daha büyük olmalıdır.")
            .Validate(o => o.FreeThreshold >= 0m, "Shipping:FreeThreshold 0 veya daha büyük olmalıdır.")
            .ValidateOnStart();
        services.AddScoped<IShippingSettings, DatabaseShippingSettings>();
        services.AddScoped<IShippingSettingsRepository, ShippingSettingsRepository>();

        services.Configure<PaymentsOptions>(configuration.GetSection(PaymentsOptions.SectionName));
        services.Configure<IyzicoOptions>(configuration.GetSection(IyzicoOptions.SectionName));
        services.AddSingleton<IPaymentUrls, ConfigurationPaymentUrls>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        var paymentProvider = configuration[$"{PaymentsOptions.SectionName}:Provider"] ?? "Iyzico";
        if (string.Equals(paymentProvider, "Fake", StringComparison.OrdinalIgnoreCase))
        {
            if (!allowFakePayments)
            {
                throw new InvalidOperationException(
                    "Fake ödeme sağlayıcısı yalnızca Development ve Testing ortamlarında kullanılabilir.");
            }

            services.AddSingleton<FakePaymentGateway>();
            services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<FakePaymentGateway>());
        }
        else
        {
            services.AddScoped<IPaymentGateway, IyzicoPaymentAdapter>();
        }

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<NotificationsOptions>(configuration.GetSection(NotificationsOptions.SectionName));
        services.AddSingleton<INotificationSettings, ConfigurationNotificationSettings>();

        if (isTesting)
        {
            services.AddSingleton<InMemoryEmailSender>();
            services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<InMemoryEmailSender>());
        }
        else
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }

        return services;
    }
}
