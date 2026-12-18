using EsraAtolye.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Payments.Persistence;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", "payments");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        // Ordering.orders.id bağı; veritabanında FK tanımlanmaz.
        builder.Property(p => p.OrderId).IsRequired();
        builder.Property(p => p.Provider).IsRequired();
        builder.Property(p => p.ProviderPaymentId);
        builder.Property(p => p.ProviderToken);
        builder.Property(p => p.Amount).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().IsRequired();
        builder.Property(p => p.OutcomeReason).HasMaxLength(Payment.OutcomeReasonMaxLength);
        builder.Property(p => p.CreatedAt).IsRequired();

        builder.HasIndex(p => p.OrderId);
        builder.HasIndex(p => p.ProviderToken);

        builder.HasMany(p => p.Items)
            .WithOne()
            .HasForeignKey(i => i.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class PaymentItemConfiguration : IEntityTypeConfiguration<PaymentItem>
{
    public void Configure(EntityTypeBuilder<PaymentItem> builder)
    {
        builder.ToTable("payment_items", "payments");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.PaymentId).IsRequired();
        builder.Property(i => i.ItemType).HasConversion<string>().IsRequired();
        builder.Property(i => i.ItemRef).IsRequired();
        builder.Property(i => i.Amount).HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(i => i.TransactionId);
        builder.Property(i => i.RefundedAt);

        builder.HasIndex(i => i.PaymentId);
    }
}
