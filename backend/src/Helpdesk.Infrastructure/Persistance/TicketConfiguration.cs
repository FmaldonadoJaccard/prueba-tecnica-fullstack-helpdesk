using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> b)
    {
        b.ToTable("TICKETS");
        b.HasKey(t => t.Id);
        b.Property(t => t.Id).HasColumnName("TICKET_ID").ValueGeneratedOnAdd();
        b.Property(t => t.Title).HasColumnName("TITLE").HasMaxLength(120).IsRequired();
        b.Property(t => t.Description).HasColumnName("DESCRIPTION").HasMaxLength(2000).IsRequired();

        b.Property(t => t.Priority).HasColumnName("PRIORITY_ID").HasConversion<int>();
        b.Property(t => t.Status).HasColumnName("STATUS_ID").HasConversion<int>();

        b.Property(t => t.CreatedAt).HasColumnName("CREATED_AT");
        b.Property(t => t.UpdatedAt).HasColumnName("UPDATED_AT");
        b.Property(t => t.CreatedBy).HasColumnName("CREATED_BY");

        b.HasOne(t => t.CreatedByUser)
            .WithMany()
            .HasForeignKey(t => t.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(t => t.Comments)
            .WithOne(c => c.Ticket)
            .HasForeignKey(c => c.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Navigation(t => t.Comments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}