using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed class Address : AggregateRoot<Guid>
{
    public const int MaxAddressesPerUser = 10;

    private Address()
    {
    }

    private Address(
        Guid id,
        Guid userId,
        string title,
        string fullName,
        string phone,
        string city,
        string district,
        string addressLine,
        bool isDefault) : base(id)
    {
        UserId = userId;
        Title = title;
        FullName = fullName;
        Phone = phone;
        City = city;
        District = district;
        AddressLine = addressLine;
        IsDefault = isDefault;
    }

    /// <summary>Identity.users.id bağı; veritabanında FK yoktur.</summary>
    public Guid UserId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    public string District { get; private set; } = string.Empty;

    public string AddressLine { get; private set; } = string.Empty;

    public bool IsDefault { get; private set; }

    public static Address Create(
        Guid userId,
        string title,
        string fullName,
        string phone,
        string city,
        string district,
        string addressLine,
        bool isDefault,
        Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(userId);
        Guard.AgainstNullOrEmpty(title);
        Guard.AgainstNullOrEmpty(fullName);
        Guard.AgainstNullOrEmpty(phone);
        Guard.AgainstNullOrEmpty(city);
        Guard.AgainstNullOrEmpty(district);
        Guard.AgainstNullOrEmpty(addressLine);

        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return new Address(
            entityId,
            userId,
            title.Trim(),
            fullName.Trim(),
            phone.Trim(),
            city.Trim(),
            district.Trim(),
            addressLine.Trim(),
            isDefault);
    }

    public void Update(
        string title,
        string fullName,
        string phone,
        string city,
        string district,
        string addressLine)
    {
        Guard.AgainstNullOrEmpty(title);
        Guard.AgainstNullOrEmpty(fullName);
        Guard.AgainstNullOrEmpty(phone);
        Guard.AgainstNullOrEmpty(city);
        Guard.AgainstNullOrEmpty(district);
        Guard.AgainstNullOrEmpty(addressLine);

        Title = title.Trim();
        FullName = fullName.Trim();
        Phone = phone.Trim();
        City = city.Trim();
        District = district.Trim();
        AddressLine = addressLine.Trim();
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
    }

    /// <summary>İlk adres her zaman varsayılan olur; isDefault true ise diğerlerinin varsayılanı kalkar.</summary>
    public static void ApplyDefaultRulesOnAdd(IReadOnlyCollection<Address> existingAddresses, Address added)
    {
        if (existingAddresses.Count == 0)
        {
            added.SetDefault(true);
            return;
        }

        if (added.IsDefault)
        {
            foreach (var existing in existingAddresses)
            {
                existing.SetDefault(false);
            }
        }
        else if (!existingAddresses.Any(a => a.IsDefault))
        {
            added.SetDefault(true);
        }
    }

    /// <summary>Güncelleme sonrasında en az bir adres varken tam olarak bir varsayılan adres kalmasını sağlar.</summary>
    public static void ApplyDefaultRulesOnUpdate(
        IReadOnlyCollection<Address> userAddresses,
        Address updated,
        bool requestedIsDefault)
    {
        var others = userAddresses.Where(a => a.Id != updated.Id).ToList();

        if (requestedIsDefault || others.Count == 0)
        {
            foreach (var other in others)
            {
                other.SetDefault(false);
            }

            updated.SetDefault(true);
            return;
        }

        var wasDefault = updated.IsDefault;
        updated.SetDefault(false);

        if (wasDefault || !others.Any(a => a.IsDefault))
        {
            var nextDefault = others
                .OrderBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(a => a.Id)
                .First();
            nextDefault.SetDefault(true);
        }
    }

    /// <summary>Varsayılan adres silinirse kalanlardan başlığa göre ilki varsayılan olur.</summary>
    public static void ApplyDefaultRulesOnDelete(IReadOnlyCollection<Address> remainingAddresses, bool deletedWasDefault)
    {
        if (remainingAddresses.Count == 0)
        {
            return;
        }

        if (deletedWasDefault || !remainingAddresses.Any(a => a.IsDefault))
        {
            foreach (var address in remainingAddresses)
            {
                address.SetDefault(false);
            }

            var nextDefault = remainingAddresses
                .OrderBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(a => a.Id)
                .First();
            nextDefault.SetDefault(true);
        }
    }
}
