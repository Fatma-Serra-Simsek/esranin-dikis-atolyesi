using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Catalog;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record SetWorkshopFabricStatusCommand(Guid Id, bool IsActive) : ICommand<Result>;

internal sealed class SetWorkshopFabricStatusCommandHandler(
    IRepository<Fabric, Guid> fabricRepository,
    IUnitOfWork unitOfWork,
    ICatalogCache catalogCache) : ICommandHandler<SetWorkshopFabricStatusCommand, Result>
{
    public async Task<Result> Handle(
        SetWorkshopFabricStatusCommand command,
        CancellationToken cancellationToken)
    {
        var fabric = await fabricRepository.GetByIdAsync(command.Id, cancellationToken);
        if (fabric is null)
        {
            return Result.Failure(CatalogErrors.FabricNotFound);
        }

        var result = command.IsActive ? fabric.Activate() : fabric.Deactivate();
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        catalogCache.InvalidateFabrics();
        return Result.Success();
    }
}
