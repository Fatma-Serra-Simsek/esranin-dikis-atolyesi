using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record SetWorkshopProductStatusCommand(Guid Id, bool IsActive) : ICommand<Result>;

internal sealed class SetWorkshopProductStatusCommandHandler(
    IRepository<Product, Guid> productRepository,
    IUnitOfWork unitOfWork,
    ICatalogCache catalogCache) : ICommandHandler<SetWorkshopProductStatusCommand, Result>
{
    public async Task<Result> Handle(
        SetWorkshopProductStatusCommand command,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(command.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure(CatalogErrors.ProductNotFound);
        }

        var result = command.IsActive ? product.Activate() : product.Deactivate();
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        catalogCache.InvalidateProducts();
        return Result.Success();
    }
}
