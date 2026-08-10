using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("ApplicationUsers");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).IsRequired().HasMaxLength(100);
        builder.Property(u => u.NormalizedEmail).IsRequired().HasMaxLength(100);
        builder.Property(u => u.UserName).IsRequired().HasMaxLength(256);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);
        builder.Property(u => u.PhoneNumber).HasMaxLength(10);
        builder.Property(u => u.FirstName).HasMaxLength(50);
        builder.Property(u => u.LastName).HasMaxLength(50);
        builder.Property(u => u.ProfilePictureUrl).HasMaxLength(1024);
        builder.Property(u => u.Role).IsRequired().HasMaxLength(50);
        builder.Property(u => u.EmailVerificationToken).HasMaxLength(128);
        builder.Property(u => u.PasswordResetToken).HasMaxLength(128);
        builder.Property(u => u.Status).HasConversion<string>();

        // Unique index: each email can only exist once per tenant
        builder.HasIndex(u => new { u.NormalizedEmail, u.TenantId })
            .IsUnique()
            .HasDatabaseName("IX_ApplicationUsers_Email_TenantId");

        // Separate index for global email lookup (SuperAdmin operations)
        builder.HasIndex(u => u.NormalizedEmail)
            .HasDatabaseName("IX_ApplicationUsers_NormalizedEmail");

        // Unique index: phone number must be globally unique (filtered: excludes NULLs)
        builder.HasIndex(u => u.PhoneNumber)
            .IsUnique()
            .HasFilter("\"PhoneNumber\" IS NOT NULL")
            .HasDatabaseName("IX_ApplicationUsers_PhoneNumber");

        builder.HasMany(u => u.RefreshTokens)
            .WithOne(rt => rt.User)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Audit fields
        builder.Property(u => u.CreatedAt).IsRequired();
        builder.Property(u => u.CreatedBy).HasMaxLength(256);
        builder.Property(u => u.UpdatedAt);
        builder.Property(u => u.UpdatedBy).HasMaxLength(256);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.TokenHash).IsRequired().HasMaxLength(128);
        builder.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(rt => rt.DeviceInfo).HasMaxLength(512);
        builder.Property(rt => rt.IpAddress).HasMaxLength(45); // IPv6 max length

        builder.HasIndex(rt => rt.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_RefreshTokens_TokenHash");

        builder.HasIndex(rt => rt.UserId)
            .HasDatabaseName("IX_RefreshTokens_UserId");
    }
}
