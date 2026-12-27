using System.Text.Json;
using EsraAtolye.Domain.Assistant;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EsraAtolye.Infrastructure.Assistant.Seed;

/// <summary>
/// Asistanın başlangıç SSS kayıtları (g8-02). Tablo boşsa Assistant/Seed/faqs.json yüklenir; dolu tabloya dokunulmaz.
/// G9'daki SSS yönetimi (g9-05) bu kayıtları başlangıç verisi olarak kullanır.
/// </summary>
public static class AssistantSeeder
{
    public const string ConfigurationKey = "Seed:Assistant";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        if (!provider.GetRequiredService<IConfiguration>().GetValue(ConfigurationKey, true))
        {
            return;
        }

        var dbContext = provider.GetRequiredService<AppDbContext>();
        if (await dbContext.Set<AssistantFaq>().AnyAsync(cancellationToken))
        {
            return;
        }

        var items = await ReadSeedAsync(cancellationToken);
        var now = provider.GetRequiredService<TimeProvider>().GetUtcNow();
        foreach (var item in items)
        {
            var faq = AssistantFaq.Create(item.Question, item.Answer, item.Category, isActive: true, now, item.Id);
            if (faq.IsFailure)
            {
                throw new InvalidOperationException($"SSS seed kaydı geçersiz ({item.Id}): {faq.Error.Message}");
            }

            dbContext.Set<AssistantFaq>().Add(faq.Value);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("AssistantSeeder")
            .LogInformation("Asistan SSS seed'i yüklendi: {Count} kayıt", items.Count);
    }

    public static async Task<IReadOnlyList<FaqSeedItem>> ReadSeedAsync(CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assistant", "Seed", "faqs.json");
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<FaqSeedItem>>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException($"SSS seed dosyası okunamadı: {path}");
    }

    public sealed record FaqSeedItem(Guid Id, string Question, string Answer, string? Category);
}
