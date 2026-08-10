using FluentAssertions;
using PGMS.Domain.Entities.Tenants;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Tenants;

/// <summary>
/// Unit tests for the Subscription entity — verifies plan limits, expiry logic, and renewals.
/// </summary>
public sealed class SubscriptionEntityTests
{
    // ────────────────────────────────────────────────────────────────────────
    // FACTORY
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Create_TrialPlan_SetsCorrectLimits()
    {
        var tenantId = Guid.NewGuid();
        var sub = Subscription.Create(tenantId, PlanType.Trial, DateTimeOffset.UtcNow);

        sub.MaxUsers.Should().Be(5);
        sub.MaxProperties.Should().Be(1);
        sub.IsActive.Should().BeTrue();
        sub.PlanType.Should().Be(PlanType.Trial);
    }

    [Fact]
    public void Create_StarterPlan_SetsCorrectLimits()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Starter, DateTimeOffset.UtcNow);
        sub.MaxUsers.Should().Be(20);
        sub.MaxProperties.Should().Be(3);
    }

    [Fact]
    public void Create_ProfessionalPlan_SetsCorrectLimits()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Professional, DateTimeOffset.UtcNow);
        sub.MaxUsers.Should().Be(100);
        sub.MaxProperties.Should().Be(10);
    }

    [Fact]
    public void Create_EnterprisePlan_SetsUnlimitedLimits()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Enterprise, DateTimeOffset.UtcNow);
        sub.MaxUsers.Should().Be(int.MaxValue);
        sub.MaxProperties.Should().Be(int.MaxValue);
    }

    // ────────────────────────────────────────────────────────────────────────
    // EXPIRY
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void IsExpired_WhenExpiresAtIsNull_ReturnsFalse()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Enterprise, DateTimeOffset.UtcNow, null);
        sub.IsExpired().Should().BeFalse();
    }

    [Fact]
    public void IsExpired_WhenExpiresAtIsInFuture_ReturnsFalse()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Trial, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(30));
        sub.IsExpired().Should().BeFalse();
    }

    [Fact]
    public void IsExpired_WhenExpiresAtIsInPast_ReturnsTrue()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Trial, DateTimeOffset.UtcNow.AddDays(-60),
            DateTimeOffset.UtcNow.AddDays(-1));
        sub.IsExpired().Should().BeTrue();
    }

    // ────────────────────────────────────────────────────────────────────────
    // RENEW
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Renew_ExtendsFutureExpiryByMonths()
    {
        var current = DateTimeOffset.UtcNow.AddDays(10);
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Trial, DateTimeOffset.UtcNow, current);

        sub.Renew(3);

        sub.ExpiresAt.Should().BeCloseTo(current.AddMonths(3), TimeSpan.FromSeconds(5));
        sub.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Renew_WhenExpired_ExtendsFromNow()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Starter,
            DateTimeOffset.UtcNow.AddDays(-60), DateTimeOffset.UtcNow.AddDays(-1));

        sub.Renew(1);

        sub.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMonths(1), TimeSpan.FromSeconds(5));
        sub.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Renew_WithZeroMonths_Throws()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Trial, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(30));
        var act = () => sub.Renew(0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ────────────────────────────────────────────────────────────────────────
    // PLAN CHANGE
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ChangePlan_UpgradesToProfessional_UpdatesLimits()
    {
        var sub = Subscription.Create(Guid.NewGuid(), PlanType.Trial, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(30));

        sub.ChangePlan(PlanType.Professional);

        sub.PlanType.Should().Be(PlanType.Professional);
        sub.MaxUsers.Should().Be(100);
        sub.MaxProperties.Should().Be(10);
    }
}
