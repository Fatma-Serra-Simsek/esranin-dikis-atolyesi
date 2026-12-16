using EsraAtolye.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Catalog.Persistence;

internal sealed class FabricConfiguration : IEntityTypeConfiguration<Fabric>
{
    public void Configure(EntityTypeBuilder<Fabric> builder)
    {
        builder.ToTable("fabrics", "catalog");

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        builder.Property(f => f.Name).IsRequired();
        builder.Property(f => f.Type).IsRequired();
        builder.Property(f => f.Color).IsRequired();
        builder.Property(f => f.Composition).IsRequired();
        builder.Property(f => f.StretchLevel).HasConversion<string>().IsRequired();
        builder.Property(f => f.ThicknessLevel).HasConversion<string>().IsRequired();
        builder.Property(f => f.CareInstructions);
        builder.Property(f => f.PricePerMeter).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(f => f.StockMeters).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(f => f.IsActive).IsRequired();

        builder.Ignore(f => f.IsInStock);

        builder.HasMany(f => f.Images)
            .WithOne()
            .HasForeignKey(i => i.FabricId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(f => f.Images)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class FabricImageConfiguration : IEntityTypeConfiguration<FabricImage>
{
    public void Configure(EntityTypeBuilder<FabricImage> builder)
    {
        builder.ToTable("fabric_images", "catalog");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.FabricId).IsRequired();
        builder.Property(i => i.Url).IsRequired();
        builder.Property(i => i.SortOrder).IsRequired();
    }
}
