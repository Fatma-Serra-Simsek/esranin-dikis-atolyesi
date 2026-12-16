using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class Category : AggregateRoot<Guid>
{
    private Category()
    {
    }

    private Category(Guid id, string name, Slug slug, int sortOrder, bool isActive) : base(id)
    {
        Name = name;
        Slug = slug;
        SortOrder = sortOrder;
        IsActive = isActive;
    }

    public string Name { get; private set; } = string.Empty;

    public Slug Slug { get; private set; } = null!;

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<Category> Create(string? name, string? slug, int sortOrder, bool isActive = true, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Category>(CatalogErrors.InvalidName);
        }

        var slugResult = Slug.Create(slug);
        if (slugResult.IsFailure)
        {
            return Result.Failure<Category>(slugResult.Error);
        }

        var entityId = id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid();
        return Result.Success(new Category(entityId, name.Trim(), slugResult.Value, sortOrder, isActive));
    }
}
