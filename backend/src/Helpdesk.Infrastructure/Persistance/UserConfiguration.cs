using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("USERS");
        b.HasKey(u => u.Id);
        b.Property(u => u.Id).HasColumnName("USER_ID").ValueGeneratedOnAdd();
        b.Property(u => u.Email).HasColumnName("EMAIL").HasMaxLength(255).IsRequired();
        b.Property(u => u.DisplayName).HasColumnName("DISPLAY_NAME").HasMaxLength(120).IsRequired();
        b.Property(u => u.PasswordHash).HasColumnName("PASSWORD_HASH").HasMaxLength(255).IsRequired();
        b.Property(u => u.CreatedAt).HasColumnName("CREATED_AT");
    }
}