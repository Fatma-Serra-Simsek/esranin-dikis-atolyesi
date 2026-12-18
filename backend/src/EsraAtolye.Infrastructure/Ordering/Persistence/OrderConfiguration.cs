using System.Text.Json;
using EsraAtolye.Domain.Ordering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Ordering.Persistence;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", "ordering");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.OrderNo).IsRequired();
        builder.Property(o => o.UserId).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().IsRequired();
        builder.Property(o => o.ShippingMode).HasConversion<string>().IsRequired();
        builder.Property(o => o.Subtotal).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(o => o.ShippingFee).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(o => o.Total).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(o => o.ShippingAddress)
            .HasColumnType("jsonb")
            .HasConversion(
                address => JsonSerializer.Serialize(address, JsonOptions),
                json => JsonSerializer.Deserialize<ShippingAddress>(json, JsonOptions)!)
            .IsRequired();
        builder.Property(o => o.TrackingNo);
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.PaidAt);

        builder.HasIndex(o => o.OrderNo).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.CreatedAt });

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items", "ordering", table =>
        {
            table.HasCheckConstraint(
                "ck_order_items_reference_xor",
                "(product_variant_id IS NOT NULL AND custom_order_id IS NULL) OR (product_variant_id IS NULL AND custom_order_id IS NOT NULL)");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.OrderId).IsRequired();
        builder.Property(i => i.Kind).HasConversion<string>().IsRequired();
        builder.Property(i => i.ProductVariantId);
        builder.Property(i => i.CustomOrderId);
        builder.Property(i => i.ProductName).IsRequired();
        builder.Property(i => i.Size);
        builder.Property(i => i.UnitPrice).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(i => i.Quantity).IsRequired();
        builder.Ignore(i => i.LineTotal);
    }
}
