using System.Text.Json;
using EsraAtolye.Domain.Tailoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Tailoring.Persistence;

internal sealed class CustomDesignConfiguration : IEntityTypeConfiguration<CustomDesign>
{
    public void Configure(EntityTypeBuilder<CustomDesign> builder)
    {
        builder.ToTable("custom_designs", "tailoring");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.UserId).IsRequired();
        builder.Property(d => d.TemplateId).IsRequired();
        builder.Property(d => d.FabricId).IsRequired();
        builder.Property(d => d.CreatedAt).IsRequired();

        builder.HasOne<GarmentTemplate>()
            .WithMany()
            .HasForeignKey(d => d.TemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Selections)
            .WithOne()
            .HasForeignKey(s => s.DesignId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(d => d.Selections)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class CustomDesignSelectionConfiguration : IEntityTypeConfiguration<CustomDesignSelection>
{
    public void Configure(EntityTypeBuilder<CustomDesignSelection> builder)
    {
        builder.ToTable("custom_design_selections", "tailoring");

        builder.HasKey(s => new { s.DesignId, s.OptionId });

        builder.HasOne<TemplateOption>()
            .WithMany()
            .HasForeignKey(s => s.OptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomOrderConfiguration : IEntityTypeConfiguration<CustomOrder>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<CustomOrder> builder)
    {
        builder.ToTable("custom_orders", "tailoring");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.OrderNo).IsRequired();
        builder.Property(o => o.UserId).IsRequired();
        builder.Property(o => o.DesignId).IsRequired();
        builder.Property(o => o.Measurements)
            .HasColumnType("jsonb")
            .HasConversion(
                entries => JsonSerializer.Serialize(entries, JsonOptions),
                json => JsonSerializer.Deserialize<MeasurementEntry[]>(json, JsonOptions) ?? Array.Empty<MeasurementEntry>(),
                new ValueComparer<IReadOnlyList<MeasurementEntry>>(
                    (left, right) => left!.SequenceEqual(right!),
                    entries => entries.Aggregate(0, (hash, entry) => HashCode.Combine(hash, entry.GetHashCode())),
                    entries => entries.ToArray()))
            .IsRequired();
        // Ödemeden önce boş; g7-02'de ödeme anında siparişin teslimat adresi kopyalanır (20 Aralık kararı).
        builder.Property(o => o.ShippingAddress)
            .HasColumnType("jsonb")
            .HasConversion(
                address => JsonSerializer.Serialize(address, JsonOptions),
                json => JsonSerializer.Deserialize<ShippingAddress>(json, JsonOptions)!);
        builder.Property(o => o.TrackingNo);
        builder.Property(o => o.Status).HasConversion<string>().IsRequired();
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Ignore(o => o.LatestQuote);

        builder.HasIndex(o => o.OrderNo).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.CreatedAt });

        // Panel listesi (g7-01): durum filtresi ve tarih sıralaması.
        builder.HasIndex(o => new { o.Status, o.CreatedAt });

        builder.HasOne<CustomDesign>()
            .WithMany()
            .HasForeignKey(o => o.DesignId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Quotes)
            .WithOne()
            .HasForeignKey(q => q.CustomOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Quotes)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        builder.HasMany(o => o.StatusHistory)
            .WithOne()
            .HasForeignKey(h => h.CustomOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.StatusHistory)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("quotes", "tailoring");

        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedNever();
        builder.Property(q => q.CustomOrderId).IsRequired();
        builder.Property(q => q.Price).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(q => q.DeliveryDays).IsRequired();
        builder.Property(q => q.Note);
        builder.Property(q => q.ValidUntil).IsRequired();
        builder.Property(q => q.CreatedBy).IsRequired();
        builder.Property(q => q.CreatedAt).IsRequired();
    }
}

internal sealed class CustomOrderStatusChangeConfiguration : IEntityTypeConfiguration<CustomOrderStatusChange>
{
    public void Configure(EntityTypeBuilder<CustomOrderStatusChange> builder)
    {
        builder.ToTable("custom_order_status_history", "tailoring");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder.Property(h => h.CustomOrderId).IsRequired();
        builder.Property(h => h.FromStatus).HasConversion<string>();
        builder.Property(h => h.ToStatus).HasConversion<string>().IsRequired();
        builder.Property(h => h.ChangedBy).IsRequired();
        builder.Property(h => h.ChangedAt).IsRequired();
    }
}
