using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Addresses;

public sealed record ListAddressesQuery(Guid UserId) : IQuery<Result<IReadOnlyList<AddressDto>>>;

internal sealed class ListAddressesQueryHandler(IAddressRepository addressRepository)
    : IQueryHandler<ListAddressesQuery, Result<IReadOnlyList<AddressDto>>>
{
    public async Task<Result<IReadOnlyList<AddressDto>>> Handle(
        ListAddressesQuery query,
        CancellationToken cancellationToken)
    {
        var addresses = await addressRepository.ListByUserIdAsync(query.UserId, cancellationToken);
        IReadOnlyList<AddressDto> result = addresses
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
            .Select(AddressDto.FromEntity)
            .ToArray();

        return Result.Success(result);
    }
}

public sealed record CreateAddressCommand(
    Guid UserId,
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine,
    bool IsDefault) : ICommand<Result<AddressDto>>;

internal sealed class CreateAddressCommandValidator : AbstractValidator<CreateAddressCommand>
{
    public CreateAddressCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Title).ApplyTitleRules();
        RuleFor(x => x.FullName).ApplyFullNameRules();
        RuleFor(x => x.Phone).ApplyPhoneRules();
        RuleFor(x => x.City).ApplyCityRules();
        RuleFor(x => x.District).ApplyDistrictRules();
        RuleFor(x => x.AddressLine).ApplyAddressLineRules();
    }
}

internal sealed class CreateAddressCommandHandler(
    IAddressRepository addressRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<CreateAddressCommand, Result<AddressDto>>
{
    public async Task<Result<AddressDto>> Handle(
        CreateAddressCommand command,
        CancellationToken cancellationToken)
    {
        var existing = await addressRepository.ListByUserIdAsync(command.UserId, cancellationToken);
        if (existing.Count >= Address.MaxAddressesPerUser)
        {
            return Result.Failure<AddressDto>(OrderingErrors.AddressLimitReached);
        }

        var address = Address.Create(
            command.UserId,
            command.Title,
            command.FullName,
            command.Phone,
            command.City,
            command.District,
            command.AddressLine,
            command.IsDefault);

        Address.ApplyDefaultRulesOnAdd(existing, address);
        addressRepository.Add(address);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(AddressDto.FromEntity(address));
    }
}

public sealed record UpdateAddressCommand(
    Guid UserId,
    Guid AddressId,
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine,
    bool IsDefault) : ICommand<Result<AddressDto>>;

internal sealed class UpdateAddressCommandValidator : AbstractValidator<UpdateAddressCommand>
{
    public UpdateAddressCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.AddressId).NotEmpty();
        RuleFor(x => x.Title).ApplyTitleRules();
        RuleFor(x => x.FullName).ApplyFullNameRules();
        RuleFor(x => x.Phone).ApplyPhoneRules();
        RuleFor(x => x.City).ApplyCityRules();
        RuleFor(x => x.District).ApplyDistrictRules();
        RuleFor(x => x.AddressLine).ApplyAddressLineRules();
    }
}

internal sealed class UpdateAddressCommandHandler(
    IAddressRepository addressRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateAddressCommand, Result<AddressDto>>
{
    public async Task<Result<AddressDto>> Handle(
        UpdateAddressCommand command,
        CancellationToken cancellationToken)
    {
        var userAddresses = await addressRepository.ListByUserIdAsync(command.UserId, cancellationToken);
        var address = userAddresses.FirstOrDefault(a => a.Id == command.AddressId);
        if (address is null)
        {
            return Result.Failure<AddressDto>(OrderingErrors.AddressNotFound);
        }

        address.Update(
            command.Title,
            command.FullName,
            command.Phone,
            command.City,
            command.District,
            command.AddressLine);

        Address.ApplyDefaultRulesOnUpdate(userAddresses, address, command.IsDefault);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(AddressDto.FromEntity(address));
    }
}

public sealed record DeleteAddressCommand(Guid UserId, Guid AddressId) : ICommand<Result>;

internal sealed class DeleteAddressCommandHandler(
    IAddressRepository addressRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteAddressCommand, Result>
{
    public async Task<Result> Handle(DeleteAddressCommand command, CancellationToken cancellationToken)
    {
        var userAddresses = await addressRepository.ListByUserIdAsync(command.UserId, cancellationToken);
        var address = userAddresses.FirstOrDefault(a => a.Id == command.AddressId);
        if (address is null)
        {
            return Result.Failure(OrderingErrors.AddressNotFound);
        }

        var deletedWasDefault = address.IsDefault;
        addressRepository.Remove(address);

        var remaining = userAddresses.Where(a => a.Id != address.Id).ToList();
        Address.ApplyDefaultRulesOnDelete(remaining, deletedWasDefault);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
