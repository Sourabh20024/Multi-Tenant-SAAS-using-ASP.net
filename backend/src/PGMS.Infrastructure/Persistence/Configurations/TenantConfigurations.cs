using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Tenants;

namespace PGMS.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core table/column mapping for the Tenant aggregate.
/// </summary>
public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
        builder.Property(t => t.Slug).IsRequired().HasMaxLength(100);
        builder.Property(t => t.ContactEmail).IsRequired().HasMaxLength(256);
        builder.Property(t => t.ContactPhone).HasMaxLength(20);
        builder.Property(t => t.LogoUrl).HasMaxLength(2048);
        builder.Property(t => t.TimeZone).IsRequired().HasMaxLength(100);
        builder.Property(t => t.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(30);

        // Slug must be globally unique (SuperAdmin creates tenants)
        builder.HasIndex(t => t.Slug)
            .IsUnique()
            .HasDatabaseName("IX_Tenants_Slug");

        builder.HasIndex(t => t.Status)
            .HasDatabaseName("IX_Tenants_Status");

        // Navigation: one-to-one Subscription
        builder.HasOne(t => t.Subscription)
            .WithOne(s => s.Tenant)
            .HasForeignKey<Subscription>(s => s.SubscriptionTenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Audit fields
        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.UpdatedAt).IsRequired();
    }
}

/// <summary>
/// EF Core table/column mapping for the Subscription entity.
/// </summary>
public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("Subscriptions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.PlanType).HasConversion<string>().HasMaxLength(30);
        builder.Property(s => s.StartsAt).IsRequired();
        builder.Property(s => s.MaxUsers).IsRequired();
        builder.Property(s => s.MaxProperties).IsRequired();
        builder.Property(s => s.IsActive).IsRequired();

        // One-to-one FK back to Tenant is configured in TenantConfiguration
        builder.HasIndex(s => s.SubscriptionTenantId)
            .IsUnique()
            .HasDatabaseName("IX_Subscriptions_TenantId");

        builder.HasIndex(s => s.IsActive)
            .HasDatabaseName("IX_Subscriptions_IsActive");

        // Audit fields
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
    }
}
