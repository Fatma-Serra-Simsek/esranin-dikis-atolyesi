using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EsraAtolye.Infrastructure.Tailoring.Seed;

/// <summary>
/// Şablon, seçenek ve ölçü başvuru verisi (G6 ortak kararları). Şablonlar örnek değil başvuru verisidir;
/// Seed:Tailoring bütün ortamlarda açıktır. Seeder eksik olanı ekler, var olanı değiştirmez.
/// </summary>
public static class TailoringSeeder
{
    public const string ConfigurationKey = "Seed:Tailoring";

    public static readonly Guid SkirtTemplateId = Guid.Parse("7e3a1c10-5d2b-4f6a-9c01-000000000001");
    public static readonly Guid DressTemplateId = Guid.Parse("7e3a1c10-5d2b-4f6a-9c01-000000000002");
    public static readonly Guid ShirtTemplateId = Guid.Parse("7e3a1c10-5d2b-4f6a-9c01-000000000003");

    // Seçenek kimlikleri: 7e3a1c10-5d2b-4f6a-9c02-00000000TGNN (T: şablon 1–3, G: grup 1–5, NN: sıra).
    // Kimlikler seed sırasıyla arttığı için seçenekler kimliğe göre sıralanınca seed sırası korunur.
    private static readonly IReadOnlyList<TemplateSeed> Templates =
    [
        new(1, TemplateCodes.Skirt, "Etek",
        [
            new(OptionGroup.Length, [("mini", "Mini"), ("midi", "Midi"), ("maxi", "Maxi")]),
            new(OptionGroup.Pocket, [("no-pocket", "Cepsiz"), ("side-pocket", "Yan cep")]),
            new(OptionGroup.Closure, [("zipper", "Fermuar"), ("buttons", "Düğme")])
        ]),
        new(2, TemplateCodes.Dress, "Elbise",
        [
            new(OptionGroup.Collar, [("round-neck", "Yuvarlak yaka"), ("v-neck", "V yaka"), ("square-neck", "Kare yaka")]),
            new(OptionGroup.Sleeve, [("short-sleeve", "Kısa kol"), ("long-sleeve", "Uzun kol"), ("sleeveless", "Kolsuz")]),
            new(OptionGroup.Length, [("mini", "Mini"), ("midi", "Midi"), ("maxi", "Maxi")]),
            new(OptionGroup.Pocket, [("no-pocket", "Cepsiz"), ("side-pocket", "Yan cep")]),
            new(OptionGroup.Closure, [("zipper", "Fermuar"), ("buttons", "Düğme")])
        ]),
        new(3, TemplateCodes.Shirt, "Gömlek",
        [
            new(OptionGroup.Collar, [("classic-collar", "Klasik yaka"), ("mandarin-collar", "Hakim yaka"), ("camp-collar", "Apaş yaka")]),
            new(OptionGroup.Sleeve, [("short-sleeve", "Kısa kol"), ("three-quarter-sleeve", "Truvakar kol"), ("long-sleeve", "Uzun kol")]),
            new(OptionGroup.Length, [("regular", "Normal"), ("cropped", "Kısa"), ("tunic", "Tunik")]),
            new(OptionGroup.Pocket, [("no-pocket", "Cepsiz"), ("chest-pocket", "Göğüs cebi")]),
            new(OptionGroup.Closure, [("buttons", "Düğme"), ("hidden-placket", "Gizli pat")])
        ])
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        if (!provider.GetRequiredService<IConfiguration>().GetValue<bool>(ConfigurationKey))
        {
            return;
        }

        var dbContext = provider.GetRequiredService<AppDbContext>();
        var existing = await dbContext.Set<GarmentTemplate>().ToListAsync(cancellationToken);
        var addedTemplates = 0;
        var addedOptions = 0;

        foreach (var seed in Templates)
        {
            var template = existing.FirstOrDefault(t => t.Id == TemplateId(seed.Number));
            var isNew = template is null;
            if (template is null)
            {
                template = EnsureSuccess(
                    GarmentTemplateFactory.Create(seed.Code, seed.Name, TemplateId(seed.Number)),
                    $"Şablon ({seed.Code})");
            }

            foreach (var group in seed.Groups)
            {
                var groupNumber = (int)group.Group + 1;
                for (var i = 0; i < group.Options.Count; i++)
                {
                    var optionId = OptionId(seed.Number, groupNumber, i + 1);
                    if (template.Options.Any(o => o.Id == optionId))
                    {
                        continue;
                    }

                    var (code, name) = group.Options[i];
                    var option = EnsureSuccess(
                        template.AddOption(group.Group, code, name, optionId),
                        $"Seçenek ({seed.Code}/{code})");

                    if (!isNew)
                    {
                        dbContext.Add(option);
                    }

                    addedOptions++;
                }
            }

            var measurementCountBefore = template.Measurements.Count;
            template.SyncMeasurements();
            if (!isNew)
            {
                foreach (var measurement in template.Measurements.Skip(measurementCountBefore))
                {
                    dbContext.Add(measurement);
                }
            }

            if (isNew)
            {
                dbContext.Set<GarmentTemplate>().Add(template);
                addedTemplates++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (addedTemplates > 0 || addedOptions > 0)
        {
            provider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("TailoringSeeder")
                .LogInformation(
                    "Özel dikim şablonları yüklendi: {TemplateCount} şablon, {OptionCount} seçenek.",
                    addedTemplates,
                    addedOptions);
        }
    }

    private static Guid TemplateId(int number) => number switch
    {
        1 => SkirtTemplateId,
        2 => DressTemplateId,
        _ => ShirtTemplateId
    };

    private static Guid OptionId(int templateNumber, int groupNumber, int order) =>
        Guid.Parse($"7e3a1c10-5d2b-4f6a-9c02-00000000{templateNumber}{groupNumber}{order:D2}");

    private static T EnsureSuccess<T>(Result<T> result, string context) =>
        result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException(
                $"Seed verisi domain kuralını ihlal ediyor ({context}): {result.Error.Code} - {result.Error.Message}");

    private sealed record TemplateSeed(int Number, string Code, string Name, IReadOnlyList<GroupSeed> Groups);

    private sealed record GroupSeed(OptionGroup Group, IReadOnlyList<(string Code, string Name)> Options);
}
