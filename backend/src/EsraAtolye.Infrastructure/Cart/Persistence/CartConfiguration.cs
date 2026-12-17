using EsraAtolye.Domain.Cart;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Infrastructure.Cart.Persistence;

internal sealed class CartConfiguration : IEntityTypeConfiguration<CartEntity>
{
    public void Configure(EntityTypeBuilder<CartEntity> builder)
    {
        builder.ToTable("carts", "cart");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        // Identity.users.id bağı; veritabanında FK tanımlanmaz.
        builder.Property(c => c.UserId);
        builder.Property(c => c.GuestToken);
        builder.Property(c => c.UpdatedAt).IsRequired();

        builder.HasIndex(c => c.GuestToken).IsUnique();
        builder.HasIndex(c => c.UserId)
            .IsUnique()
            .HasFilter("user_id IS NOT NULL");

        builder.HasMany(c => c.Items)
            .WithOne()
            .HasForeignKey(i => i.CartId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("cart_items", "cart", table =>
        {
            table.HasCheckConstraint(
                "ck_cart_items_reference_xor",
                "(product_variant_id IS NOT NULL AND custom_order_id IS NULL) OR (product_variant_id IS NULL AND custom_order_id IS NOT NULL)");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.CartId).IsRequired();
        builder.Property(i => i.Kind).HasConversion<string>().IsRequired();
        builder.Property(i => i.ProductVariantId);
        builder.Property(i => i.CustomOrderId);
        builder.Property(i => i.Quantity).IsRequired();
    }
}
