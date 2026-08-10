using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGMS.Domain.Entities.Billing;
using PGMS.Domain.Entities.Payments;

namespace PGMS.Infrastructure.Persistence.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(50);
        builder.Property(i => i.BillingPeriodStart).IsRequired();
        builder.Property(i => i.BillingPeriodEnd).IsRequired();
        builder.Property(i => i.IssueDate).IsRequired();
        builder.Property(i => i.DueDate).IsRequired();
        
        builder.Property(i => i.SubTotal)
            .HasColumnType("numeric(12,2)")
            .IsRequired();
        
        builder.Property(i => i.TaxAmount)
            .HasColumnType("numeric(12,2)")
            .IsRequired();
        
        builder.Property(i => i.TotalAmount)
            .HasColumnType("numeric(12,2)")
            .IsRequired();
        
        builder.Property(i => i.OutstandingAmount)
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(i => i.Status)
            .HasDatabaseName("IX_Invoices_Status");

        builder.HasIndex(i => new { i.TenantId, i.InvoiceNumber })
            .IsUnique()
            .HasDatabaseName("IX_Invoices_TenantId_InvoiceNumber");

        // Navigation: one-to-many items
        builder.HasMany(i => i.Items)
            .WithOne()
            .HasForeignKey(item => item.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
{
    public void Configure(EntityTypeBuilder<InvoiceItem> builder)
    {
        builder.ToTable("InvoiceItems");
        builder.HasKey(item => item.Id);

        builder.Property(item => item.Description).IsRequired().HasMaxLength(250);
        builder.Property(item => item.Amount).HasColumnType("numeric(12,2)").IsRequired();
        builder.Property(item => item.Quantity).IsRequired();
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
    }
}

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Amount).HasColumnType("numeric(12,2)").IsRequired();
        builder.Property(p => p.PaymentMethod).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(p => p.TransactionReference).HasMaxLength(150);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(p => p.Date).IsRequired();

        builder.HasIndex(p => p.Status)
            .HasDatabaseName("IX_Payments_Status");

        builder.HasIndex(p => new { p.TenantId, p.TransactionReference })
            .HasDatabaseName("IX_Payments_TenantId_TransactionRef");

        // Navigation: one-to-many allocations
        builder.HasMany(p => p.Allocations)
            .WithOne()
            .HasForeignKey(a => a.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocations");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Amount).HasColumnType("numeric(12,2)").IsRequired();

        builder.HasIndex(a => new { a.PaymentId, a.InvoiceId })
            .HasDatabaseName("IX_PaymentAllocations_PaymentId_InvoiceId");
    }
}
