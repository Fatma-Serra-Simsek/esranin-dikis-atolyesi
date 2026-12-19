using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

/// <summary>Kullanıcının ölçü profili (FR-6.3). Kullanıcı başına tek profil vardır.</summary>
public sealed class MeasurementProfile : AggregateRoot<Guid>
{
    public const int MaxNameLength = 60;

    private readonly List<MeasurementValue> _values = [];

    private MeasurementProfile()
    {
    }

    private MeasurementProfile(Guid id, Guid userId, string name, DateTimeOffset updatedAt) : base(id)
    {
        UserId = userId;
        Name = name;
        UpdatedAt = updatedAt;
    }

    /// <summary>Identity.users.id bağı; veritabanında FK yoktur.</summary>
    public Guid UserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<MeasurementValue> Values => _values;

    public static MeasurementProfile Create(Guid userId, string name, DateTimeOffset now, Guid? id = null)
    {
        Guard.AgainstNullOrEmpty(userId);
        Guard.AgainstNullOrEmpty(name);

        var profileId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return new MeasurementProfile(profileId, userId, name.Trim(), now);
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Guard.AgainstNullOrEmpty(name);
        Name = name.Trim();
        UpdatedAt = now;
    }

    /// <summary>Gönderilen kodları ekler ya da günceller; gönderilmeyen ölçülere dokunmaz.</summary>
    public void Upsert(IReadOnlyDictionary<string, decimal> values, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(values);

        foreach (var (code, valueCm) in values)
        {
            Guard.AgainstNullOrEmpty(code);
            var existing = _values.FirstOrDefault(v => v.MeasurementCode == code);
            if (existing is null)
            {
                _values.Add(new MeasurementValue(Id, code, valueCm));
            }
            else
            {
                existing.Change(valueCm);
            }
        }

        UpdatedAt = now;
    }
}
