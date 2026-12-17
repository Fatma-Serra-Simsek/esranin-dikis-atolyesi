using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;

namespace EsraAtolye.Application.Catalog.Workshop;

internal static class WorkshopFabricValidationRules
{
    public const int MaxNameLength = 120;
    public const int MaxTypeLength = 50;
    public const int MaxColorLength = 50;
    public const int MaxCompositionLength = 120;
    public const int MaxCareInstructionsLength = 500;
    public const decimal MaxPricePerMeter = 1_000_000m;
    public const decimal MaxStockMeters = 100_000m;
    public const int MaxImages = 4;
    public const string FabricsUploadPrefix = "/uploads/fabrics/";

    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    public static bool TryParseStretchLevel(string? value, out StretchLevel level) =>
        Enum.TryParse(value, ignoreCase: false, out level) && Enum.IsDefined(level);

    public static bool TryParseThicknessLevel(string? value, out ThicknessLevel level) =>
        Enum.TryParse(value, ignoreCase: false, out level) && Enum.IsDefined(level);

    public static async Task<bool> AllFabricImagesExistAsync(
        IReadOnlyList<string>? urls,
        IFileStorage fileStorage,
        CancellationToken cancellationToken)
    {
        if (urls is null || urls.Count == 0)
        {
            return true;
        }

        foreach (var url in urls)
        {
            if (string.IsNullOrWhiteSpace(url)
                || !url.StartsWith(FabricsUploadPrefix, StringComparison.Ordinal)
                || !await fileStorage.ExistsAsync(url, cancellationToken))
            {
                return false;
            }
        }

        return true;
    }

    public static WorkshopFabricDto ToWorkshopDto(Fabric fabric)
    {
        var images = fabric.Images
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new FabricImageDto(i.Id, i.Url, i.SortOrder))
            .ToList();

        return new WorkshopFabricDto(
            fabric.Id,
            fabric.Name,
            fabric.Type,
            fabric.Color,
            fabric.Composition,
            fabric.StretchLevel.ToString(),
            fabric.ThicknessLevel.ToString(),
            fabric.PricePerMeter,
            fabric.CareInstructions,
            fabric.StockMeters,
            images,
            fabric.IsActive);
    }
}
