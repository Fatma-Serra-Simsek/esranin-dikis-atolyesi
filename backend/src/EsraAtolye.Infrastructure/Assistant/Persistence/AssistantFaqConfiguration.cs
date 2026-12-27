using EsraAtolye.Domain.Assistant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsraAtolye.Infrastructure.Assistant.Persistence;

internal sealed class AssistantFaqConfiguration : IEntityTypeConfiguration<AssistantFaq>
{
    public void Configure(EntityTypeBuilder<AssistantFaq> builder)
    {
        builder.ToTable("assistant_faqs", "assistant");

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        builder.Property(f => f.Question).IsRequired();
        builder.Property(f => f.Answer).IsRequired();
        builder.Property(f => f.Category);
        builder.Property(f => f.IsActive).IsRequired();
        builder.Property(f => f.UpdatedAt).IsRequired();
    }
}
