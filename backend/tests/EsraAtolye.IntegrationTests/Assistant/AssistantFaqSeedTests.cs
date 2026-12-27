using System.Text.RegularExpressions;
using EsraAtolye.Application.Assistant;
using EsraAtolye.Domain.Assistant;
using EsraAtolye.Infrastructure.Assistant.Seed;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Assistant;

public sealed partial class AssistantFaqSeedTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _app = ShoppingTestHost.Create(factory);

    public async Task InitializeAsync()
    {
        await ShoppingTestHost.EnsureDatabaseReadyAsync(_app);
        await using var scope = _app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<AssistantFaq>().ExecuteDeleteAsync();
        scope.ServiceProvider.GetRequiredService<IFaqReader>().InvalidateCache();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Seed_loads_20_active_faqs_into_empty_table_once()
    {
        await AssistantSeeder.SeedAsync(_app.Services);
        await AssistantSeeder.SeedAsync(_app.Services);

        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var faqs = await db.Set<AssistantFaq>().AsNoTracking().ToListAsync();

        Assert.Equal(20, faqs.Count);
        Assert.All(faqs, f => Assert.True(f.IsActive));
        Assert.Equal(4, faqs.Select(f => f.Category).Distinct().Count());
        Assert.All(faqs.GroupBy(f => f.Category), g => Assert.Equal(5, g.Count()));
    }

    [Fact]
    public async Task Seed_answers_contain_no_price_or_date()
    {
        var items = await AssistantSeeder.ReadSeedAsync();

        // BR-10: fiyat, indirim ve kesin teslim tarihi yazılmaz.
        Assert.All(items, item =>
        {
            Assert.DoesNotMatch(PriceOrDatePattern(), item.Answer);
            Assert.DoesNotContain("@", item.Answer);
        });
    }

    [Fact]
    public async Task Faq_reader_returns_only_active_faqs_after_cache_is_cleared()
    {
        await AssistantSeeder.SeedAsync(_app.Services);

        await using (var scope = _app.Services.CreateAsyncScope())
        {
            var reader = scope.ServiceProvider.GetRequiredService<IFaqReader>();
            Assert.Equal(20, (await reader.GetActiveAsync()).Count);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var faq = await db.Set<AssistantFaq>().OrderBy(f => f.Id).FirstAsync();
            faq.Update(faq.Question, faq.Answer, faq.Category, isActive: false, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();

            // Önbellek temizlenmeden eski liste döner (5 dakika); G9'daki SSS yönetimi temizler.
            Assert.Equal(20, (await reader.GetActiveAsync()).Count);
            reader.InvalidateCache();
        }

        await using (var scope = _app.Services.CreateAsyncScope())
        {
            var active = await scope.ServiceProvider.GetRequiredService<IFaqReader>().GetActiveAsync();
            Assert.Equal(19, active.Count);
        }
    }

    [GeneratedRegex(@"(\d+\s*(TL|₺|lira|gün|hafta|ay))|(\d{1,2}[./]\d{1,2}[./]\d{2,4})|indirim|kampanya", RegexOptions.IgnoreCase)]
    private static partial Regex PriceOrDatePattern();
}
