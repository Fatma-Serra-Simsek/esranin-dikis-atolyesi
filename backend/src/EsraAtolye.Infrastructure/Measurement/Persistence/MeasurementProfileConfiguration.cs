using EsraAtolye.Domain.Measurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Measurement.Persistence;

internal sealed class MeasurementProfileConfiguration : IEntityTypeConfiguration<MeasurementProfile>
{
    public void Configure(EntityTypeBuilder<MeasurementProfile> builder)
    {
        builder.ToTable("measurement_profiles", "measurement");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.UserId).IsRequired();
        builder.Property(p => p.Name).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        // Kullanıcı başına tek profil (sözleşme); birden çok profil v1.0'da.
        builder.HasIndex(p => p.UserId).IsUnique();

        builder.HasMany(p => p.Values)
            .WithOne()
            .HasForeignKey(v => v.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Values)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class MeasurementValueConfiguration : IEntityTypeConfiguration<MeasurementValue>
{
    public void Configure(EntityTypeBuilder<MeasurementValue> builder)
    {
        builder.ToTable("measurement_values", "measurement");

        builder.HasKey(v => new { v.ProfileId, v.MeasurementCode });
        builder.Property(v => v.MeasurementCode).IsRequired();
        builder.Property(v => v.ValueCm).HasColumnType("numeric(5,1)").IsRequired();
    }
}
