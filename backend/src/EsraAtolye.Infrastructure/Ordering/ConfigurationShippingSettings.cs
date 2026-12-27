using Microsoft.Extensions.DependencyInjection;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace EsraAtolye.Infrastructure.Ordering;

/// <summary>
/// IShippingSettings'in veritabanı uygulaması (g7-04). Değer kısa süreli önbelleklenir; güncellemede önbellek silinir.
/// Satır henüz yoksa yapılandırmadaki değerler (Shipping:Fee, Shipping:FreeThreshold) kullanılır.
/// </summary>
internal sealed class DatabaseShippingSettings(
    AppDbContext dbContext,
    IMemoryCache cache,
    IOptions<ShippingOptions> options) : IShippingSettings
{
    internal const string CacheKey = "ordering:shipping-settings";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    private ShippingSettingsSnapshot? _snapshot;

    public decimal Fee => Snapshot.Fee;

    public decimal FreeThreshold => Snapshot.FreeThreshold ?? 0m;

    public bool IsFreeShippingEnabled => Snapshot.FreeThreshold.HasValue;

    private ShippingSettingsSnapshot Snapshot => _snapshot ??= cache.GetOrCreate(CacheKey, entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = CacheDuration;
        var row = dbContext.Set<ShippingSettings>()
            .AsNoTracking()
            .FirstOrDefault(s => s.Id == ShippingSettings.SingletonId);
        return row is null
            ? new ShippingSettingsSnapshot(options.Value.Fee, options.Value.FreeThreshold)
            : new ShippingSettingsSnapshot(row.ShippingFee, row.FreeShippingThreshold);
    })!;

    private sealed record ShippingSettingsSnapshot(decimal Fee, decimal? FreeThreshold);
}

internal sealed class ShippingSettingsRepository(
    AppDbContext dbContext,
    IMemoryCache cache,
    IOptions<ShippingOptions> options) : IShippingSettingsRepository
{
    public async Task<ShippingSettings> GetOrCreateAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.Set<ShippingSettings>()
            .FirstOrDefaultAsync(s => s.Id == ShippingSettings.SingletonId, cancellationToken);
        if (settings is not null)
        {
            return settings;
        }

        settings = ShippingSettings.CreateInitial(options.Value.Fee, options.Value.FreeThreshold, now).Value;
        dbContext.Set<ShippingSettings>().Add(settings);
        return settings;
    }

    public void InvalidateCache() => cache.Remove(DatabaseShippingSettings.CacheKey);
}

/// <summary>Development açılışında, migration'dan sonra ilk satırı yapılandırmadan bir kez oluşturur.</summary>
public static class ShippingSettingsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await dbContext.Set<ShippingSettings>().AnyAsync(cancellationToken))
        {
            return;
        }

        var options = scope.ServiceProvider.GetRequiredService<IOptions<ShippingOptions>>().Value;
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        dbContext.Set<ShippingSettings>().Add(ShippingSettings.CreateInitial(options.Fee, options.FreeThreshold, now).Value);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
