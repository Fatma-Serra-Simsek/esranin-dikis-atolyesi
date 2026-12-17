using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Application.Identity;
using EsraAtolye.Infrastructure.Catalog;
using EsraAtolye.Infrastructure.Catalog.Seed;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Common.Storage;
using EsraAtolye.Infrastructure.Identity;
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
        string? contentRootPath = null)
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
        services.AddSingleton<ICatalogCache, CatalogCache>();
        services.AddSingleton<IFileStorage>(sp => new LocalFileStorage(
            CatalogSeeder.ResolveStorageRoot(sp.GetRequiredService<IConfiguration>(), resolvedContentRoot)));
        services.AddSingleton<IImageProcessor, SkiaSharpImageProcessor>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IProductQueries, ProductQueries>();
        services.AddScoped<IFabricQueries, FabricQueries>();
        services.AddScoped(typeof(IRepository<,>), typeof(EfRepository<,>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
