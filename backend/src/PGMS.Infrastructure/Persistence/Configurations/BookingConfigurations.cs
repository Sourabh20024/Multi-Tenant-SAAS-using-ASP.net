using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Bookings;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.FullName).IsRequired().HasMaxLength(150);
        builder.Property(b => b.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Email).HasMaxLength(100);
        builder.Property(b => b.ExpectedCheckInDate).IsRequired();
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(b => b.RejectionReason).HasMaxLength(250);
        builder.Property(b => b.Notes).HasMaxLength(500);

        builder.HasIndex(b => b.Status)
            .HasDatabaseName("IX_Bookings_Status");

        builder.HasIndex(b => new { b.TenantId, b.MobileNumber })
            .HasDatabaseName("IX_Bookings_TenantId_MobileNumber");

        // Navigation: one-to-many History
        builder.HasMany(b => b.History)
            .WithOne(h => h.Booking)
            .HasForeignKey(h => h.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BookingHistoryConfiguration : IEntityTypeConfiguration<BookingHistory>
{
    public void Configure(EntityTypeBuilder<BookingHistory> builder)
    {
        builder.ToTable("BookingHistories");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.Notes).HasMaxLength(250);
        builder.Property(h => h.CreatedAt).IsRequired();
    }
}
