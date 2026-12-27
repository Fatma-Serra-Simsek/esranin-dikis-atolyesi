using EsraAtolye.Domain.Ordering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Ordering.Persistence;

internal sealed class ShippingSettingsConfiguration : IEntityTypeConfiguration<ShippingSettings>
{
    public void Configure(EntityTypeBuilder<ShippingSettings> builder)
    {
        builder.ToTable("shipping_settings", "ordering", table =>
            table.HasCheckConstraint("ck_shipping_settings_singleton", "id = 1"));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.ShippingFee).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(s => s.FreeShippingThreshold).HasColumnType("numeric(10,2)");
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Property(s => s.UpdatedBy);
    }
}
