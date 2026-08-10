using FluentAssertions;
using PGMS.Domain.Entities.Tenants;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Tenants;

/// <summary>
/// Pure domain unit tests for the Tenant aggregate entity.
/// No EF, no DI, no infrastructure — only domain logic.
/// </summary>
public sealed class TenantEntityTests
{
    // ────────────────────────────────────────────────────────────────────────
    // FACTORY — Create
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Create_WithValidInputs_SetsPropertiesCorrectly()
    {
        var tenant = Tenant.Create("Sunrise PG", "sunrise-pg", "owner@sunrise.com", "+911234567890");

        tenant.Id.Should().NotBe(Guid.Empty);
        tenant.Name.Should().Be("Sunrise PG");
        tenant.Slug.Should().Be("sunrise-pg");
        tenant.ContactEmail.Should().Be("owner@sunrise.com");
        tenant.ContactPhone.Should().Be("+911234567890");
        tenant.Status.Should().Be(TenantStatus.PendingSetup);
        tenant.IsActive.Should().BeFalse();
        tenant.TimeZone.Should().Be("Asia/Kolkata");
        tenant.CurrencyCode.Should().Be("INR");
    }

    [Fact]
    public void Create_SlugIsStoredLowercase()
    {
        var tenant = Tenant.Create("My PG", "MY-PG-SLUG", "a@b.com");
        tenant.Slug.Should().Be("my-pg-slug");
    }

    [Fact]
    public void Create_ContactEmailIsStoredLowercase()
    {
        var tenant = Tenant.Create("My PG", "my-pg", "OWNER@EXAMPLE.COM");
        tenant.ContactEmail.Should().Be("owner@example.com");
    }

    [Fact]
    public void Create_WithoutPhone_ContactPhoneIsNull()
    {
        var tenant = Tenant.Create("My PG", "my-pg", "a@b.com");
        tenant.ContactPhone.Should().BeNull();
    }

    [Fact]
    public void Create_WithNullOrEmptyName_ThrowsArgumentException()
    {
        var act = () => Tenant.Create("", "slug", "a@b.com");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithNullOrEmptySlug_ThrowsArgumentException()
    {
        var act = () => Tenant.Create("Name", " ", "a@b.com");
        act.Should().Throw<ArgumentException>();
    }

    // ────────────────────────────────────────────────────────────────────────
    // STATUS TRANSITIONS
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Activate_SetsStatusToActiveAndIsActiveTrue()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com");
        tenant.Activate();

        tenant.Status.Should().Be(TenantStatus.Active);
        tenant.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Suspend_SetsStatusToSuspended()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com");
        tenant.Activate();
        tenant.Suspend();

        tenant.Status.Should().Be(TenantStatus.Suspended);
        tenant.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_SetsStatusToInactive()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com");
        tenant.Activate();
        tenant.Deactivate();

        tenant.Status.Should().Be(TenantStatus.Inactive);
        tenant.IsActive.Should().BeFalse();
    }

    // ────────────────────────────────────────────────────────────────────────
    // UPDATE SETTINGS
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void UpdateSettings_UpdatesAllEditableFields()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com");

        tenant.UpdateSettings("New Name", "+917722222222", "https://cdn.example.com/logo.png", "UTC", "USD");

        tenant.Name.Should().Be("New Name");
        tenant.ContactPhone.Should().Be("+917722222222");
        tenant.LogoUrl.Should().Be("https://cdn.example.com/logo.png");
        tenant.TimeZone.Should().Be("UTC");
        tenant.CurrencyCode.Should().Be("USD");
    }

    [Fact]
    public void UpdateSettings_CurrencyCodeIsNormalisedToUppercase()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com");
        tenant.UpdateSettings("Name", null, null, "UTC", "inr");
        tenant.CurrencyCode.Should().Be("INR");
    }

    [Fact]
    public void UpdateSettings_NullLogoAndPhone_ClearsFields()
    {
        var tenant = Tenant.Create("PG", "pg", "a@b.com", "+91000");
        tenant.UpdateSettings("Name", null, null, "UTC", "INR");
        tenant.ContactPhone.Should().BeNull();
        tenant.LogoUrl.Should().BeNull();
    }
}
