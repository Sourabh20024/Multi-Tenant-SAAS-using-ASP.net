using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Properties;

namespace PGMS.Infrastructure.Persistence.Configurations;

/// <summary>EF Core table/column mapping for Property, Floor, Room, and Bed entities.</summary>

public sealed class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("Properties");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Address).IsRequired().HasMaxLength(500);
        builder.Property(p => p.City).IsRequired().HasMaxLength(100);
        builder.Property(p => p.State).IsRequired().HasMaxLength(100);
        builder.Property(p => p.PinCode).IsRequired().HasMaxLength(20);
        builder.Property(p => p.ContactPhone).HasMaxLength(20);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.TotalFloors).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);

        // Unique property name per tenant
        builder.HasIndex(p => new { p.TenantId, p.Name })
            .IsUnique()
            .HasDatabaseName("IX_Properties_TenantId_Name");

        builder.HasIndex(p => p.Status)
            .HasDatabaseName("IX_Properties_Status");

        builder.HasIndex(p => p.City)
            .HasDatabaseName("IX_Properties_City");

        // Navigation: one-to-many Floors
        builder.HasMany(p => p.Floors)
            .WithOne(f => f.Property)
            .HasForeignKey(f => f.PropertyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
    }
}

public sealed class FloorConfiguration : IEntityTypeConfiguration<Floor>
{
    public void Configure(EntityTypeBuilder<Floor> builder)
    {
        builder.ToTable("Floors");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.FloorNumber).IsRequired();
        builder.Property(f => f.FloorName).IsRequired().HasMaxLength(100);

        // Unique floor number per property
        builder.HasIndex(f => new { f.PropertyId, f.FloorNumber })
            .IsUnique()
            .HasDatabaseName("IX_Floors_PropertyId_FloorNumber");

        // Navigation: one-to-many Rooms
        builder.HasMany(f => f.Rooms)
            .WithOne(r => r.Floor)
            .HasForeignKey(r => r.FloorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(f => f.CreatedAt).IsRequired();
        builder.Property(f => f.UpdatedAt).IsRequired();
    }
}

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RoomNumber).IsRequired().HasMaxLength(20);
        builder.Property(r => r.RoomType).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.Capacity).IsRequired();
        builder.Property(r => r.MonthlyRent).HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.Amenities).HasMaxLength(500);

        // Unique room number per floor
        builder.HasIndex(r => new { r.FloorId, r.RoomNumber })
            .IsUnique()
            .HasDatabaseName("IX_Rooms_FloorId_RoomNumber");

        builder.HasIndex(r => r.PropertyId)
            .HasDatabaseName("IX_Rooms_PropertyId");

        builder.HasIndex(r => r.Status)
            .HasDatabaseName("IX_Rooms_Status");

        // Navigation: one-to-many Beds
        builder.HasMany(r => r.Beds)
            .WithOne(b => b.Room)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        // Navigation: many-to-one Property (denormalized FK)
        builder.HasOne(r => r.Property)
            .WithMany()
            .HasForeignKey(r => r.PropertyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();
    }
}

public sealed class BedConfiguration : IEntityTypeConfiguration<Bed>
{
    public void Configure(EntityTypeBuilder<Bed> builder)
    {
        builder.ToTable("Beds");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.BedLabel).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(30);

        // Unique bed label per room
        builder.HasIndex(b => new { b.RoomId, b.BedLabel })
            .IsUnique()
            .HasDatabaseName("IX_Beds_RoomId_BedLabel");

        builder.HasIndex(b => b.PropertyId)
            .HasDatabaseName("IX_Beds_PropertyId");

        builder.HasIndex(b => b.Status)
            .HasDatabaseName("IX_Beds_Status");

        // Navigation: many-to-one Property (denormalized FK)
        builder.HasOne(b => b.Room)
            .WithMany(r => r.Beds)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.UpdatedAt).IsRequired();
    }
}
