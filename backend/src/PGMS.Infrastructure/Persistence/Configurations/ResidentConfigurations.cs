using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Residents;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class ResidentConfiguration : IEntityTypeConfiguration<Resident>
{
    public void Configure(EntityTypeBuilder<Resident> builder)
    {
        builder.ToTable("Residents");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.FullName).IsRequired().HasMaxLength(150);
        builder.Property(r => r.Email).HasMaxLength(100);
        builder.Property(r => r.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(r => r.DateOfBirth).IsRequired();
        builder.Property(r => r.Gender).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.GovernmentIdType).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.GovernmentIdNumber).IsRequired().HasMaxLength(50);
        builder.Property(r => r.Address).IsRequired().HasMaxLength(500);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);

        // Unique mobile number per tenant
        builder.HasIndex(r => new { r.TenantId, r.MobileNumber })
            .IsUnique()
            .HasDatabaseName("IX_Residents_TenantId_MobileNumber");

        // Unique government ID number per tenant
        builder.HasIndex(r => new { r.TenantId, r.GovernmentIdNumber })
            .IsUnique()
            .HasDatabaseName("IX_Residents_TenantId_GovernmentIdNumber");

        builder.HasIndex(r => r.Status)
            .HasDatabaseName("IX_Residents_Status");

        // Navigation: one-to-many Documents
        builder.HasMany(r => r.Documents)
            .WithOne(d => d.Resident)
            .HasForeignKey(d => d.ResidentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Navigation: one-to-many EmergencyContacts
        builder.HasMany(r => r.EmergencyContacts)
            .WithOne(c => c.Resident)
            .HasForeignKey(c => c.ResidentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Navigation: one-to-many Stays
        builder.HasMany(r => r.Stays)
            .WithOne(s => s.Resident)
            .HasForeignKey(s => s.ResidentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Navigation: one-to-many Leaves
        builder.HasMany(r => r.Leaves)
            .WithOne(l => l.Resident)
            .HasForeignKey(l => l.ResidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();
    }
}

public sealed class ResidentDocumentConfiguration : IEntityTypeConfiguration<ResidentDocument>
{
    public void Configure(EntityTypeBuilder<ResidentDocument> builder)
    {
        builder.ToTable("ResidentDocuments");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.DocumentType).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.FileName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.FileUrl).IsRequired().HasMaxLength(500);
        builder.Property(d => d.VerificationStatus).IsRequired().HasMaxLength(20);

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.UpdatedAt).IsRequired();
    }
}

public sealed class ResidentEmergencyContactConfiguration : IEntityTypeConfiguration<ResidentEmergencyContact>
{
    public void Configure(EntityTypeBuilder<ResidentEmergencyContact> builder)
    {
        builder.ToTable("ResidentEmergencyContacts");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Relationship).IsRequired().HasMaxLength(50);
        builder.Property(c => c.MobileNumber).IsRequired().HasMaxLength(20);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
    }
}

public sealed class ResidentStayConfiguration : IEntityTypeConfiguration<ResidentStay>
{
    public void Configure(EntityTypeBuilder<ResidentStay> builder)
    {
        builder.ToTable("ResidentStays");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.CheckInDate).IsRequired();
        builder.Property(s => s.CheckOutDate);
        builder.Property(s => s.IsActive).IsRequired();

        builder.HasIndex(s => s.PropertyId)
            .HasDatabaseName("IX_ResidentStays_PropertyId");

        builder.HasIndex(s => s.BedId)
            .HasDatabaseName("IX_ResidentStays_BedId");

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
    }
}

public sealed class ResidentLeaveConfiguration : IEntityTypeConfiguration<ResidentLeave>
{
    public void Configure(EntityTypeBuilder<ResidentLeave> builder)
    {
        builder.ToTable("ResidentLeaves");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.LeaveType).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.StartDate).IsRequired();
        builder.Property(l => l.EndDate).IsRequired();
        builder.Property(l => l.Reason).HasMaxLength(500);

        builder.Property(l => l.CreatedAt).IsRequired();
        builder.Property(l => l.UpdatedAt).IsRequired();
    }
}
