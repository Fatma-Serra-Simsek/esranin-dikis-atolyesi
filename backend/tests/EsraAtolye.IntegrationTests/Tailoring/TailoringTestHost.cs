using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.Infrastructure.Tailoring.Seed;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Tailoring;

/// <summary>
/// G6 özel dikim testleri için ortak kurulum: Testing ortamı, kullanıcılar test içinde, şablon seed'i açık.
/// User-secrets ve dış servis kullanılmaz.
/// </summary>
public static class TailoringTestHost
{
    public static readonly Guid SkirtId = TailoringSeeder.SkirtTemplateId;
    public static readonly Guid DressId = TailoringSeeder.DressTemplateId;
    public static readonly Guid ShirtId = TailoringSeeder.ShirtTemplateId;

    public static WebApplicationFactory<Program> Create(WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", ShoppingTestHost.TestSigningKey);
            builder.UseSetting("Payments:Provider", "Fake");
            builder.UseSetting(TailoringSeeder.ConfigurationKey, "true");
            builder.DisableCatalogSeed();
        });

    public static async Task EnsureDatabaseReadyAsync(WebApplicationFactory<Program> appFactory)
    {
        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        await IdentitySeeder.SeedAsync(appFactory.Services);
        await TailoringSeeder.SeedAsync(appFactory.Services);
    }
}
