using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Entities.Tenants;
using PGMS.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PGMS.IntegrationTests;

public class TenantIsolationTests : IDisposable
{
    private readonly DbContextOptions<PGMSDbContext> _options;
    private readonly MockCurrentUserService _mockUser;
    private readonly MockCurrentTenantService _mockTenant;
    private readonly MockDateTimeProvider _mockDateTime;
    private readonly PGMSDbContext _db;

    public TenantIsolationTests()
    {
        _options = new DbContextOptionsBuilder<PGMSDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=pgms;Username=postgres;Password=root")
            .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information)
            .Options;

        _mockUser = new MockCurrentUserService();
        _mockTenant = new MockCurrentTenantService();
        _mockDateTime = new MockDateTimeProvider();

        _db = new PGMSDbContext(_options, _mockUser, _mockTenant, _mockDateTime);

        // Ensure database is created
        _db.Database.EnsureCreated();

        // Start transaction so changes are never committed
        _db.Database.BeginTransaction();
    }

    public void Dispose()
    {
        // Rollback transaction to keep postgres clean
        _db.Database.CurrentTransaction?.Rollback();
        _db.Dispose();
    }

    [Fact]
    public async Task TenantFilter_ShouldIsolateReadQueries_BetweenDifferentTenants()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");

        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // 2. Arrange: Create properties for both tenants.
        // We temporarily bypass tenant filter injection by mockTenant = null/SuperAdmin
        _mockTenant.TenantId = null;

        var propA = Property.Create("Property A", "Addr A", "City A", "State A", "123", 2);
        propA.GetType().GetProperty("TenantId")!.SetValue(propA, tenantA.Id);

        var propB = Property.Create("Property B", "Addr B", "City B", "State B", "456", 2);
        propB.GetType().GetProperty("TenantId")!.SetValue(propB, tenantB.Id);

        _db.Properties.AddRange(propA, propB);
        await _db.SaveChangesAsync();

        // 3. Act & Assert: Query as Tenant A
        _mockTenant.TenantId = tenantA.Id;

        var properties = await _db.Properties.ToListAsync();
        properties.Should().ContainSingle();
        properties[0].Name.Should().Be("Property A");
        properties[0].TenantId.Should().Be(tenantA.Id);

        // Directly querying property B by ID should return null
        var directPropB = await _db.Properties.FirstOrDefaultAsync(p => p.Id == propB.Id);
        directPropB.Should().BeNull();

        // 4. Act & Assert: Query as Tenant B
        _mockTenant.TenantId = tenantB.Id;
        
        properties = await _db.Properties.ToListAsync();
        properties.Should().ContainSingle();
        properties[0].Name.Should().Be("Property B");
        properties[0].TenantId.Should().Be(tenantB.Id);

        // Directly querying property A by ID should return null
        var directPropA = await _db.Properties.FirstOrDefaultAsync(p => p.Id == propA.Id);
        directPropA.Should().BeNull();
    }

    [Fact]
    public async Task TenantFilter_ShouldOverwriteTenantId_OnEntityCreation()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");

        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // 2. Act: Logged in as Tenant A, try to create property with Tenant B's ID explicitly set
        _mockTenant.TenantId = tenantA.Id;

        var prop = Property.Create("Property Injected", "Addr", "City", "State", "123", 2);
        // Explicitly set TenantId to Tenant B
        prop.GetType().GetProperty("TenantId")!.SetValue(prop, tenantB.Id);

        _db.Properties.Add(prop);
        await _db.SaveChangesAsync();

        // 3. Assert: Verify the SaveChanges interceptor overrode the TenantId to Tenant A
        prop.TenantId.Should().Be(tenantA.Id);

        // Verify it isn't visible to Tenant B
        _mockTenant.TenantId = tenantB.Id;
        var exists = await _db.Properties.AnyAsync(p => p.Id == prop.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task CrossTenantRequest_ShouldThrowForbiddenException_ForPropertyQueryAndCommands()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");
        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // Save a property under Tenant B
        _mockTenant.TenantId = null; // Bypassed
        var propB = Property.Create("Property B", "Addr B", "City B", "State B", "456", 2);
        propB.GetType().GetProperty("TenantId")!.SetValue(propB, tenantB.Id);
        _db.Properties.Add(propB);
        await _db.SaveChangesAsync();

        // 2. Act & Assert: Execute query as Tenant A targeting Tenant B's property
        _mockTenant.TenantId = tenantA.Id;
        var propertyRepo = new PGMS.Infrastructure.Repositories.PropertyRepository(_db);
        var unitOfWork = new MockUnitOfWork();

        var query = new PGMS.Application.Features.Property.Queries.GetPropertyByIdQuery(propB.Id);
        var queryHandler = new PGMS.Application.Features.Property.Queries.GetPropertyByIdQueryHandler(propertyRepo);

        Func<Task> queryAct = () => queryHandler.Handle(query, default);
        await queryAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();

        var cmd = new PGMS.Application.Features.Property.Commands.UpdatePropertyCommand(
            propB.Id, "Name", "Addr", "City", "State", "111", 2, null, null);
        var cmdHandler = new PGMS.Application.Features.Property.Commands.UpdatePropertyCommandHandler(propertyRepo, unitOfWork);

        Func<Task> cmdAct = () => cmdHandler.Handle(cmd, default);
        await cmdAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();
    }

    [Fact]
    public async Task CrossTenantRequest_ShouldThrowForbiddenException_ForResidentQueryAndCommands()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");
        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // Create resident under Tenant B
        _mockTenant.TenantId = null;
        var resB = PGMS.Domain.Entities.Residents.Resident.Create(
            "Res B", "b@res.com", "999", DateTime.Today.AddYears(-20),
            PGMS.Domain.Enums.GenderType.Male, PGMS.Domain.Enums.DocumentType.Aadhaar, "123", "Addr");
        resB.GetType().GetProperty("TenantId")!.SetValue(resB, tenantB.Id);
        _db.Residents.Add(resB);
        await _db.SaveChangesAsync();

        // 2. Act & Assert: Execute query/commands as Tenant A
        _mockTenant.TenantId = tenantA.Id;
        var residentRepo = new PGMS.Infrastructure.Repositories.ResidentRepository(_db);
        var unitOfWork = new MockUnitOfWork();

        var query = new PGMS.Application.Features.Resident.Queries.GetResidentByIdQuery(resB.Id);
        var queryHandler = new PGMS.Application.Features.Resident.Queries.GetResidentByIdQueryHandler(residentRepo);

        Func<Task> queryAct = () => queryHandler.Handle(query, default);
        await queryAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();

        var cmd = new PGMS.Application.Features.Resident.Commands.UpdateResidentCommand(
            resB.Id, "Res A", "a@res.com", "888", DateTime.Today.AddYears(-21),
            PGMS.Domain.Enums.GenderType.Female, PGMS.Domain.Enums.DocumentType.Passport, "456", "New Addr");
        var cmdHandler = new PGMS.Application.Features.Resident.Commands.UpdateResidentCommandHandler(residentRepo, unitOfWork);

        Func<Task> cmdAct = () => cmdHandler.Handle(cmd, default);
        await cmdAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();
    }

    [Fact]
    public async Task CrossTenantRequest_ShouldThrowForbiddenException_ForBookingQueryAndCommands()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");
        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // Create booking under Tenant B
        _mockTenant.TenantId = null;
        var bookingB = PGMS.Domain.Entities.Bookings.Booking.Create(
            tenantB.Id, "Booking B", "987", "b@booking.com", DateTime.Today.AddDays(2), Guid.NewGuid(), "Notes");
        bookingB.GetType().GetProperty("TenantId")!.SetValue(bookingB, tenantB.Id);
        _db.Bookings.Add(bookingB);
        await _db.SaveChangesAsync();

        // 2. Act & Assert: Execute query/commands as Tenant A
        _mockTenant.TenantId = tenantA.Id;
        var bookingRepo = new PGMS.Infrastructure.Repositories.BookingRepository(_db);
        var bedRepo = new PGMS.Infrastructure.Repositories.BedRepository(_db);
        var propertyRepo = new PGMS.Infrastructure.Repositories.PropertyRepository(_db);
        var unitOfWork = new MockUnitOfWork();

        var query = new PGMS.Application.Features.Booking.Queries.GetBookingByIdQuery(bookingB.Id);
        var queryHandler = new PGMS.Application.Features.Booking.Queries.GetBookingByIdQueryHandler(bookingRepo, bedRepo, propertyRepo);

        Func<Task> queryAct = () => queryHandler.Handle(query, default);
        await queryAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();

        var cmd = new PGMS.Application.Features.Booking.Commands.UpdateBookingCommand(
            bookingB.Id, "Booking A", "123", "a@booking.com", DateTime.Today.AddDays(3), Guid.NewGuid(), "New Notes");
        var cmdHandler = new PGMS.Application.Features.Booking.Commands.UpdateBookingCommandHandler(bookingRepo, propertyRepo, bedRepo, unitOfWork);

        Func<Task> cmdAct = () => cmdHandler.Handle(cmd, default);
        await cmdAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();
    }

    [Fact]
    public async Task CrossTenantRequest_ShouldThrowForbiddenException_ForInvoiceQueryAndCommands()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");
        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // Create invoice under Tenant B
        _mockTenant.TenantId = null;
        var invoiceB = PGMS.Domain.Entities.Billing.Invoice.Create(
            tenantB.Id, Guid.NewGuid(), "INV-B-001", DateTime.Today, DateTime.Today.AddDays(30), DateTime.Today, DateTime.Today.AddDays(5), 0);
        invoiceB.AddLineItem("Rent", 5000, 1, PGMS.Domain.Enums.InvoiceItemType.Rent);
        invoiceB.GetType().GetProperty("TenantId")!.SetValue(invoiceB, tenantB.Id);
        _db.Invoices.Add(invoiceB);
        await _db.SaveChangesAsync();

        // 2. Act & Assert: Query/Commands as Tenant A
        _mockTenant.TenantId = tenantA.Id;
        var invoiceRepo = new PGMS.Infrastructure.Repositories.InvoiceRepository(_db);
        var residentRepo = new PGMS.Infrastructure.Repositories.ResidentRepository(_db);
        var unitOfWork = new MockUnitOfWork();

        var query = new PGMS.Application.Features.Billing.Queries.GetInvoiceByIdQuery(invoiceB.Id);
        var queryHandler = new PGMS.Application.Features.Billing.Queries.GetInvoiceByIdQueryHandler(invoiceRepo, residentRepo);

        Func<Task> queryAct = () => queryHandler.Handle(query, default);
        await queryAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();

        var cmdApprove = new PGMS.Application.Features.Billing.Commands.ApproveInvoiceCommand(invoiceB.Id);
        var cmdApproveHandler = new PGMS.Application.Features.Billing.Commands.ApproveInvoiceCommandHandler(invoiceRepo, residentRepo, unitOfWork);

        Func<Task> approveAct = () => cmdApproveHandler.Handle(cmdApprove, default);
        await approveAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();
    }

    [Fact]
    public async Task CrossTenantRequest_ShouldThrowForbiddenException_ForPaymentQueryAndCommands()
    {
        // 1. Arrange: Create two tenants
        var tenantA = Tenant.Create("Tenant A PG", "tenant-a", "a@pg.com");
        var tenantB = Tenant.Create("Tenant B PG", "tenant-b", "b@pg.com");
        _db.Tenants.AddRange(tenantA, tenantB);
        await _db.SaveChangesAsync();

        // Create payment under Tenant B
        _mockTenant.TenantId = null;
        var paymentB = PGMS.Domain.Entities.Payments.Payment.Create(
            tenantB.Id, Guid.NewGuid(), 1000, PGMS.Domain.Enums.PaymentMethod.Cash, "ref", DateTime.Today);
        paymentB.GetType().GetProperty("TenantId")!.SetValue(paymentB, tenantB.Id);
        _db.Payments.Add(paymentB);
        await _db.SaveChangesAsync();

        // 2. Act & Assert: Query as Tenant A
        _mockTenant.TenantId = tenantA.Id;
        var paymentRepo = new PGMS.Infrastructure.Repositories.PaymentRepository(_db);
        var invoiceRepo = new PGMS.Infrastructure.Repositories.InvoiceRepository(_db);
        var residentRepo = new PGMS.Infrastructure.Repositories.ResidentRepository(_db);

        var query = new PGMS.Application.Features.Payments.Queries.GetPaymentByIdQuery(paymentB.Id);
        var queryHandler = new PGMS.Application.Features.Payments.Queries.GetPaymentByIdQueryHandler(paymentRepo, invoiceRepo, residentRepo);

        var queryAct = () => queryHandler.Handle(query, default);
        await queryAct.Should().ThrowAsync<PGMS.Shared.Exceptions.ForbiddenException>();
    }

    [Fact]
    public async Task CheckInResident_ShouldUpdateBedStatusToOccupied_InDatabase()
    {
        // 1. Arrange: Create tenant, property, floor, room, and bed
        var tenant = Tenant.Create("Tenant PG", "tenant", "owner@pg.com");
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync();

        _mockTenant.TenantId = tenant.Id;

        var property = Property.Create("Test Property", "Address", "City", "State", "12345", 2);
        _db.Properties.Add(property);
        await _db.SaveChangesAsync();

        var floor = Floor.Create(property.Id, 1, "First Floor");
        _db.Floors.Add(floor);
        await _db.SaveChangesAsync();

        var room = Room.Create(floor.Id, property.Id, "101", PGMS.Domain.Enums.RoomType.Double, 2, 5000);
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();

        var bed = Bed.Create(room.Id, property.Id, "Bed-1A");
        _db.Beds.Add(bed);
        await _db.SaveChangesAsync();

        var resident = PGMS.Domain.Entities.Residents.Resident.Create(
            "John Doe", "john@doe.com", "9876543210", DateTime.UtcNow.AddYears(-22),
            PGMS.Domain.Enums.GenderType.Male, PGMS.Domain.Enums.DocumentType.Aadhaar, "123456789012", "Address");
        _db.Residents.Add(resident);
        await _db.SaveChangesAsync();

        // 2. Act: Execute check-in handler using repositories and DB context
        var residentRepo = new PGMS.Infrastructure.Repositories.ResidentRepository(_db);
        var bedRepo = new PGMS.Infrastructure.Repositories.BedRepository(_db);
        var unitOfWork = new PGMS.Infrastructure.Repositories.UnitOfWork(_db);

        var cmd = new PGMS.Application.Features.Resident.Commands.CheckInResidentCommand(
            resident.Id, bed.Id, DateTime.UtcNow);
        var handler = new PGMS.Application.Features.Resident.Commands.CheckInResidentCommandHandler(
            residentRepo, bedRepo, unitOfWork);

        var result = await handler.Handle(cmd, default);

        // 3. Assert: Verify the result is successful
        result.IsSuccess.Should().BeTrue();

        // Verify direct state from DB
        var dbBed = await _db.Beds.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == bed.Id);
        dbBed.Should().NotBeNull();
        dbBed!.Status.Should().Be(PGMS.Domain.Enums.BedStatus.Occupied);
        dbBed.IsAvailable.Should().BeFalse();
    }

    private class MockUnitOfWork : IUnitOfWork
    {
        public Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IDbTransaction>(new MockDbTransaction());

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private class MockDbTransaction : IDbTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private class MockCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.NewGuid();
        public string? Email => "test@test.com";
        public bool IsAuthenticated => true;
        public IReadOnlyList<string> Roles => new List<string> { "PgOwner" }.AsReadOnly();
        public bool IsInRole(string role) => role == "PgOwner";
    }

    private class MockCurrentTenantService : ICurrentTenantService
    {
        public Guid? TenantId { get; set; }
        public string? TenantSlug => "test-slug";
        public Guid GetRequiredTenantId() => TenantId ?? Guid.Empty;
    }

    private class MockDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
