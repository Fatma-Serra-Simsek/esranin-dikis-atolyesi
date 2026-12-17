using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Storage;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record UploadWorkshopImageCommand(
    Stream? Content,
    long Length,
    string? FileName,
    string? Target) : ICommand<Result<UploadWorkshopImageResult>>;

public sealed record UploadWorkshopImageResult(string Url);

public sealed class UploadWorkshopImageCommandValidator : AbstractValidator<UploadWorkshopImageCommand>
{
    public UploadWorkshopImageCommandValidator()
    {
        RuleFor(x => x.Content)
            .NotNull()
            .OverridePropertyName("file")
            .WithMessage("Görsel dosyası zorunludur.");

        RuleFor(x => x.Length)
            .GreaterThan(0)
            .When(x => x.Content is not null)
            .OverridePropertyName("file")
            .WithMessage("Görsel dosyası boş olamaz.");

        RuleFor(x => x.Target)
            .Must(target => target is "Product" or "Fabric")
            .OverridePropertyName("target")
            .WithMessage("Hedef yalnızca Product veya Fabric olabilir.");
    }
}

internal sealed class UploadWorkshopImageCommandHandler(
    IImageProcessor imageProcessor,
    IFileStorage fileStorage) : ICommandHandler<UploadWorkshopImageCommand, Result<UploadWorkshopImageResult>>
{
    public const long MaxImageBytes = 5 * 1024 * 1024;

    public async Task<Result<UploadWorkshopImageResult>> Handle(
        UploadWorkshopImageCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Length > MaxImageBytes)
        {
            return Result.Failure<UploadWorkshopImageResult>(CatalogErrors.ImageTooLarge);
        }

        var processed = await imageProcessor.ProcessAsync(command.Content!, cancellationToken);
        if (processed.IsFailure)
        {
            return Result.Failure<UploadWorkshopImageResult>(processed.Error);
        }

        var folder = command.Target == "Product" ? "products" : "fabrics";
        await using var webpStream = new MemoryStream(processed.Value);
        var url = await fileStorage.SaveAsync(folder, command.FileName ?? "image.webp", webpStream, cancellationToken);

        return Result.Success(new UploadWorkshopImageResult(url));
    }
}
