using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Visitors;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class VisitorConfiguration : IEntityTypeConfiguration<Visitor>
{
    public void Configure(EntityTypeBuilder<Visitor> builder)
    {
        builder.ToTable("Visitors");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.FullName).IsRequired().HasMaxLength(150);
        builder.Property(v => v.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(v => v.GovtIdType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(v => v.GovtIdNumber).IsRequired().HasMaxLength(50);
        builder.Property(v => v.BlacklistReason).HasMaxLength(500);

        // Index for fast mobile number lookups and blacklist checks
        builder.HasIndex(v => new { v.TenantId, v.MobileNumber })
            .HasDatabaseName("IX_Visitors_TenantId_Mobile");

        builder.HasMany(v => v.Visits)
            .WithOne(vv => vv.Visitor)
            .HasForeignKey(vv => vv.VisitorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(v => v.CreatedAt).IsRequired();
        builder.Property(v => v.UpdatedAt).IsRequired();
    }
}

public sealed class VisitorVisitConfiguration : IEntityTypeConfiguration<VisitorVisit>
{
    public void Configure(EntityTypeBuilder<VisitorVisit> builder)
    {
        builder.ToTable("VisitorVisits");
        builder.HasKey(vv => vv.Id);

        builder.Property(vv => vv.Purpose).IsRequired().HasMaxLength(500);
        builder.Property(vv => vv.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(vv => vv.RejectionReason).HasMaxLength(500);

        builder.HasIndex(vv => new { vv.TenantId, vv.ResidentId })
            .HasDatabaseName("IX_VisitorVisits_TenantId_ResidentId");

        builder.HasIndex(vv => new { vv.TenantId, vv.PropertyId })
            .HasDatabaseName("IX_VisitorVisits_TenantId_PropertyId");

        builder.HasIndex(vv => vv.Status)
            .HasDatabaseName("IX_VisitorVisits_Status");

        builder.HasOne(vv => vv.Pass)
            .WithOne(p => p.VisitorVisit)
            .HasForeignKey<VisitorPass>(p => p.VisitorVisitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(vv => vv.CreatedAt).IsRequired();
        builder.Property(vv => vv.UpdatedAt).IsRequired();
    }
}

public sealed class VisitorPassConfiguration : IEntityTypeConfiguration<VisitorPass>
{
    public void Configure(EntityTypeBuilder<VisitorPass> builder)
    {
        builder.ToTable("VisitorPasses");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PassCode).IsRequired().HasMaxLength(10);
        builder.Property(p => p.QRCodeUrl).HasMaxLength(1000);

        // Unique pass code per tenant (TenantId comes from the visit hierarchy through navigation)
        builder.HasIndex(p => p.PassCode)
            .HasDatabaseName("IX_VisitorPasses_PassCode");

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
    }
}

public sealed class VisitorBlacklistConfiguration : IEntityTypeConfiguration<VisitorBlacklist>
{
    public void Configure(EntityTypeBuilder<VisitorBlacklist> builder)
    {
        builder.ToTable("VisitorBlacklist");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Reason).IsRequired().HasMaxLength(500);

        builder.HasIndex(b => new { b.TenantId, b.MobileNumber })
            .HasDatabaseName("IX_VisitorBlacklist_TenantId_Mobile");

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.UpdatedAt).IsRequired();
    }
}
