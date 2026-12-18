using EsraAtolye.Domain.Ordering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Ordering.Persistence;

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("addresses", "ordering");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        // Identity.users.id bağı; veritabanında FK tanımlanmaz.
        builder.Property(a => a.UserId).IsRequired();
        builder.Property(a => a.Title).IsRequired();
        builder.Property(a => a.FullName).IsRequired();
        builder.Property(a => a.Phone).IsRequired();
        builder.Property(a => a.City).IsRequired();
        builder.Property(a => a.District).IsRequired();
        builder.Property(a => a.AddressLine).IsRequired();
        builder.Property(a => a.IsDefault).IsRequired();

        builder.HasIndex(a => a.UserId);
    }
}
