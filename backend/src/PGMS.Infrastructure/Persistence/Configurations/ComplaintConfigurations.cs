using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Complaints;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.ToTable("Complaints");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ComplaintNumber).IsRequired().HasMaxLength(50);
        builder.Property(c => c.Title).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(2000);
        builder.Property(c => c.Category).IsRequired().HasMaxLength(100);
        
        builder.Property(c => c.Priority)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.ResolutionSummary).HasMaxLength(2000);

        // Unique ComplaintNumber per Tenant
        builder.HasIndex(c => new { c.TenantId, c.ComplaintNumber })
            .IsUnique()
            .HasDatabaseName("IX_Complaints_TenantId_ComplaintNumber");

        builder.HasIndex(c => c.Status)
            .HasDatabaseName("IX_Complaints_Status");

        builder.HasIndex(c => c.PropertyId)
            .HasDatabaseName("IX_Complaints_PropertyId");

        builder.HasIndex(c => c.ResidentId)
            .HasDatabaseName("IX_Complaints_ResidentId");

        // Navigation: one-to-many notes
        builder.HasMany(c => c.Notes)
            .WithOne()
            .HasForeignKey(n => n.ComplaintId)
            .OnDelete(DeleteBehavior.Cascade);

        // Navigation: one-to-one feedback
        builder.HasOne(c => c.Feedback)
            .WithOne()
            .HasForeignKey<ComplaintFeedback>(f => f.ComplaintId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
    }
}

public sealed class ComplaintNoteConfiguration : IEntityTypeConfiguration<ComplaintNote>
{
    public void Configure(EntityTypeBuilder<ComplaintNote> builder)
    {
        builder.ToTable("ComplaintNotes");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.NoteText).IsRequired().HasMaxLength(2000);
        builder.Property(n => n.IsInternalOnly).IsRequired();

        builder.HasIndex(n => n.ComplaintId)
            .HasDatabaseName("IX_ComplaintNotes_ComplaintId");

        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.UpdatedAt).IsRequired();
    }
}

public sealed class ComplaintFeedbackConfiguration : IEntityTypeConfiguration<ComplaintFeedback>
{
    public void Configure(EntityTypeBuilder<ComplaintFeedback> builder)
    {
        builder.ToTable("ComplaintFeedbacks");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Rating).IsRequired();
        builder.Property(f => f.Comments).HasMaxLength(1000);

        builder.Property(f => f.CreatedAt).IsRequired();
        builder.Property(f => f.UpdatedAt).IsRequired();
    }
}
