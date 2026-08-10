using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace PGMS.IntegrationTests;

public class UnitTest1
{
    private readonly ITestOutputHelper _output;

    public UnitTest1(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void DumpDatabase()
    {
        var options = new DbContextOptionsBuilder<PGMSDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=pgms;Username=postgres;Password=root")
            .Options;

        var mockUser = new MockCurrentUserService();
        var mockTenant = new MockCurrentTenantService();
        var mockDateTime = new MockDateTimeProvider();

        using var db = new PGMSDbContext(options, mockUser, mockTenant, mockDateTime);

        var users = db.Users.IgnoreQueryFilters().ToList();
        _output.WriteLine($"--- USERS ({users.Count}) ---");
        foreach (var u in users)
        {
            _output.WriteLine($"Id: {u.Id}, Email: {u.Email}, Role: {u.Role}, TenantId: {u.TenantId}");
        }

        var properties = db.Properties.IgnoreQueryFilters().ToList();
        _output.WriteLine($"--- PROPERTIES ({properties.Count}) ---");
        foreach (var p in properties)
        {
            _output.WriteLine($"Id: {p.Id}, Name: {p.Name}, City: {p.City}, TenantId: {p.TenantId}, IsDeleted: {p.IsDeleted}");
        }
    }

    private class MockCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? Email => null;
        public bool IsAuthenticated => false;
        public IReadOnlyList<string> Roles => new List<string>().AsReadOnly();
        public bool IsInRole(string role) => false;
    }

    private class MockCurrentTenantService : ICurrentTenantService
    {
        public Guid? TenantId => null;
        public string? TenantSlug => null;
        public Guid GetRequiredTenantId() => Guid.Empty;
    }

    private class MockDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
