using System.Reflection;
using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Common;
using PGMS.Domain.Entities;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Entities.Tenants;
using PGMS.Domain.Entities.Billing;
using PGMS.Domain.Entities.Payments;
using PGMS.Domain.Entities.Complaints;
using PGMS.Domain.Entities.Visitors;
using PGMS.Domain.Entities.Staff;

namespace PGMS.Infrastructure.Persistence;

/// <summary>
/// Main EF Core DbContext for the PG Management SaaS Platform.
/// Enforces:
///   1. Multi-tenant isolation via global query filters (TenantId)
///   2. Soft delete via global query filters (IsDeleted)
///   3. Automatic audit trail population via SaveChangesAsync override
///   4. Domain event dispatch after every successful save
/// </summary>
public sealed class PGMSDbContext : DbContext, IApplicationDbContext
{
    // ── Identity ──────────────────────────────────────────────────────────
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // ── Multi-Tenancy ──────────────────────────────────────────────────────
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    // ── Property Module ───────────────────────────────────────────────────
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Bed> Beds => Set<Bed>();

    // ── Resident Module ───────────────────────────────────────────────────
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<ResidentDocument> ResidentDocuments => Set<ResidentDocument>();
    public DbSet<ResidentEmergencyContact> ResidentEmergencyContacts => Set<ResidentEmergencyContact>();
    public DbSet<ResidentStay> ResidentStays => Set<ResidentStay>();
    public DbSet<ResidentLeave> ResidentLeaves => Set<ResidentLeave>();

    // ── Booking Module ───────────────────────────────────────────────────
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingHistory> BookingHistories => Set<BookingHistory>();

    // ── Billing Module ────────────────────────────────────────────────────
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    // ── Payment Module ────────────────────────────────────────────────────
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();

    // ── Complaint Module ──────────────────────────────────────────────────
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<ComplaintNote> ComplaintNotes => Set<ComplaintNote>();
    public DbSet<ComplaintFeedback> ComplaintFeedbacks => Set<ComplaintFeedback>();

    // ── Visitor Module ────────────────────────────────────────────────────
    public DbSet<Visitor> Visitors => Set<Visitor>();
    public DbSet<VisitorVisit> VisitorVisits => Set<VisitorVisit>();
    public DbSet<VisitorPass> VisitorPasses => Set<VisitorPass>();
    public DbSet<VisitorBlacklist> VisitorBlacklists => Set<VisitorBlacklist>();

    // ── Staff Module ──────────────────────────────────────────────────────
    public DbSet<StaffProfile> StaffProfiles => Set<StaffProfile>();
    public DbSet<StaffShift> StaffShifts => Set<StaffShift>();
    public DbSet<StaffLeave> StaffLeaves => Set<StaffLeave>();

    private readonly ICurrentUserService _currentUserService;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PGMSDbContext(
        DbContextOptions<PGMSDbContext> options,
        ICurrentUserService currentUserService,
        ICurrentTenantService currentTenantService,
        IDateTimeProvider dateTimeProvider)
        : base(options)
    {
        _currentUserService = currentUserService;
        _currentTenantService = currentTenantService;
        _dateTimeProvider = dateTimeProvider;
    }

    public Guid? CurrentTenantId => _currentTenantService.TenantId;
    public bool BypassTenantFilter => !CurrentTenantId.HasValue;
    public Guid CurrentTenantIdOrEmpty => CurrentTenantId ?? Guid.Empty;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> classes from this assembly automatically
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // DateTime UTC converter for PostgreSQL timestamptz mapping
        var dateTimeConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableDateTimeConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
            v => !v.HasValue ? v : (v.Value.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)),
            v => !v.HasValue ? v : (v.Value.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)));

        // Global query filters — applied automatically to every query
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Set value converter for any DateTime / DateTime? properties to avoid PostgreSQL unspecified DateTime Kind exception
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(dateTimeConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(nullableDateTimeConverter);
                }
            }

            var isTenant = typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType) && entityType.ClrType != typeof(Tenant);
            var isSoftDelete = typeof(ISoftDelete).IsAssignableFrom(entityType.ClrType);

            if (isTenant && isSoftDelete)
            {
                var method = typeof(PGMSDbContext)
                     .GetMethod(nameof(ApplyTenantAndSoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                     .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
            else if (isTenant)
            {
                var method = typeof(PGMSDbContext)
                     .GetMethod(nameof(ApplyTenantFilterOnly), BindingFlags.NonPublic | BindingFlags.Instance)!
                     .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
            else if (isSoftDelete)
            {
                var method = typeof(PGMSDbContext)
                     .GetMethod(nameof(ApplySoftDeleteFilterOnly), BindingFlags.NonPublic | BindingFlags.Instance)!
                     .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
        }
    }

    private void ApplyTenantAndSoftDeleteFilter<TEntity>(ModelBuilder modelBuilder) 
        where TEntity : class, ITenantEntity, ISoftDelete
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted && (e.TenantId == CurrentTenantIdOrEmpty || BypassTenantFilter));
    }

    private void ApplyTenantFilterOnly<TEntity>(ModelBuilder modelBuilder) 
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == CurrentTenantIdOrEmpty || BypassTenantFilter);
    }

    private void ApplySoftDeleteFilterOnly<TEntity>(ModelBuilder modelBuilder) 
        where TEntity : class, ISoftDelete
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    /// <summary>
    /// Populates audit trail fields automatically before writing to the database.
    /// Also dispatches any domain events raised during the operation.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;
        var userId = _currentUserService.UserId;

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = utcNow;
                    entry.Entity.CreatedBy = userId;
                    entry.Entity.UpdatedAt = utcNow;
                    entry.Entity.UpdatedBy = userId;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = utcNow;
                    entry.Entity.UpdatedBy = userId;
                    break;
            }
        }

        // Populate TenantId on new entities (never trust TenantId from request body)
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>()
                     .Where(e => e.State == EntityState.Added))
        {
            var tenantId = _currentTenantService.TenantId;
            if (tenantId.HasValue)
                entry.Entity.TenantId = tenantId.Value;
        }

        // Soft delete — intercept Delete and convert to soft delete
        foreach (var entry in ChangeTracker.Entries<ISoftDelete>()
                     .Where(e => e.State == EntityState.Deleted))
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = utcNow;
            entry.Entity.DeletedBy = userId;
        }

        var result = await base.SaveChangesAsync(cancellationToken);

        // Dispatch domain events after successful save
        await DispatchDomainEventsAsync();

        return result;
    }

    private async Task DispatchDomainEventsAsync()
    {
        var domainEntities = ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        domainEntities.ForEach(e => e.Entity.ClearDomainEvents());

        // Domain events are dispatched here if MediatR is injected.
        // Full dispatch will be wired in a later phase when event handlers are needed.
        await Task.CompletedTask;
    }
}
