using EsraAtolye.Domain.Tailoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Tailoring.Persistence;

internal sealed class GarmentTemplateConfiguration : IEntityTypeConfiguration<GarmentTemplate>
{
    public void Configure(EntityTypeBuilder<GarmentTemplate> builder)
    {
        builder.ToTable("garment_templates", "tailoring");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Code).IsRequired();
        builder.Property(t => t.Name).IsRequired();
        builder.HasIndex(t => t.Code).IsUnique();

        // Tek tablo kalıtımı (TPH); ayırıcı sütun var olan code sütunudur.
        builder.HasDiscriminator(t => t.Code)
            .HasValue<SkirtTemplate>(TemplateCodes.Skirt)
            .HasValue<DressTemplate>(TemplateCodes.Dress)
            .HasValue<ShirtTemplate>(TemplateCodes.Shirt)
            .IsComplete();

        builder.Ignore(t => t.AllowedOptionGroups);
        builder.Ignore(t => t.MeasurementRules);
        builder.Ignore(t => t.ConditionalMeasurementRules);

        builder.HasMany(t => t.Options)
            .WithOne()
            .HasForeignKey(o => o.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Options)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        builder.HasMany(t => t.Measurements)
            .WithOne()
            .HasForeignKey(m => m.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Measurements)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class TemplateOptionConfiguration : IEntityTypeConfiguration<TemplateOption>
{
    public void Configure(EntityTypeBuilder<TemplateOption> builder)
    {
        builder.ToTable("template_options", "tailoring");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.TemplateId).IsRequired();
        builder.Property(o => o.Group)
            .HasColumnName("option_group")
            .HasConversion(
                group => group.ToString().ToLowerInvariant(),
                value => Enum.Parse<OptionGroup>(value, true))
            .IsRequired();
        builder.Property(o => o.Code).IsRequired();
        builder.Property(o => o.Name).IsRequired();

        builder.HasIndex(o => new { o.TemplateId, o.Group, o.Code }).IsUnique();
    }
}

internal sealed class TemplateMeasurementConfiguration : IEntityTypeConfiguration<TemplateMeasurement>
{
    public void Configure(EntityTypeBuilder<TemplateMeasurement> builder)
    {
        builder.ToTable("template_measurements", "tailoring");

        builder.HasKey(m => new { m.TemplateId, m.MeasurementCode });
        builder.Property(m => m.MeasurementCode).IsRequired();
        builder.Property(m => m.IsRequired).IsRequired();
    }
}
