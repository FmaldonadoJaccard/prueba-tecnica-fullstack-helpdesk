using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> b)
    {
        b.ToTable("TICKET_COMMENTS");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).HasColumnName("COMMENT_ID").ValueGeneratedOnAdd();
        b.Property(c => c.TicketId).HasColumnName("TICKET_ID");
        b.Property(c => c.Text).HasColumnName("TEXT").HasMaxLength(1000).IsRequired();
        b.Property(c => c.CreatedAt).HasColumnName("CREATED_AT");
        b.Property(c => c.CreatedBy).HasColumnName("CREATED_BY");

        // La relación con Ticket se configura en TicketConfiguration.
        b.HasOne(c => c.CreatedByUser)
            .WithMany()
            .HasForeignKey(c => c.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}