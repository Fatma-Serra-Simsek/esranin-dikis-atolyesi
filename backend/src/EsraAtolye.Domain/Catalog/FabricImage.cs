using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Catalog;

public sealed class FabricImage : Entity<Guid>
{
    private FabricImage()
    {
    }

    internal FabricImage(Guid id, Guid fabricId, string url, int sortOrder) : base(id)
    {
        FabricId = fabricId;
        Url = url;
        SortOrder = sortOrder;
    }

    public Guid FabricId { get; private set; }

    public string Url { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }
}
