using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StageFlow.Domain.Festival;

namespace StageFlow.Infrastructure.Persistence.Configurations;

public class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Price)
            .HasPrecision(10, 2);

        builder.HasOne(t => t.Festival)
            .WithMany(f => f.TicketTypes)
            .HasForeignKey(t => t.FestivalId);

        builder.HasIndex(t => new {t.FestivalId, t.Name})
            .IsUnique();
    }
}