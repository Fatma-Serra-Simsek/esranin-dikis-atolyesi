using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Common;

/// <summary>Entegrasyon testlerinde katalog seed'inin kapalı kalmasını sağlayan ortak ayarlar.</summary>
public static class TestSettings
{
    public const string CatalogSeedKey = "Seed:Catalog";

    public static IWebHostBuilder DisableCatalogSeed(this IWebHostBuilder builder) =>
        builder.UseSetting(CatalogSeedKey, "false");

    public static WebApplicationFactory<Program> WithCatalogSeedDisabled(this WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder => builder.DisableCatalogSeed());
}
