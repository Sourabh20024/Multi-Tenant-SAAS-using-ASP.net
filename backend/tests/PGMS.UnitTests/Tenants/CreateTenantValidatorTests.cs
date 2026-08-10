using FluentAssertions;
using FluentValidation.TestHelper;
using PGMS.Application.Features.Tenants.Commands;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Tenants;

/// <summary>
/// Unit tests for CreateTenantCommandValidator — verifies all FluentValidation rules.
/// </summary>
public sealed class CreateTenantValidatorTests
{
    private readonly CreateTenantCommandValidator _validator = new();

    // ────────────────────────────────────────────────────────────────────────
    // VALID INPUT
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Validate_ValidCommand_PassesAllRules()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Sunrise PG", "sunrise-pg", "owner@sunrise.com", PlanType.Trial));

        result.ShouldNotHaveAnyValidationErrors();
    }

    // ────────────────────────────────────────────────────────────────────────
    // NAME RULES
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Validate_EmptyName_ReturnsError()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "", "slug", "a@b.com", PlanType.Trial));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            new string('A', 201), "slug", "a@b.com", PlanType.Trial));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    // ────────────────────────────────────────────────────────────────────────
    // SLUG RULES
    // ────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("UPPERCASE")]
    [InlineData("has space")]
    [InlineData("special@chars!")]
    [InlineData("-starts-with-dash")]
    [InlineData("ends-with-dash-")]
    [InlineData("double--dash")]
    public void Validate_InvalidSlugFormats_ReturnError(string slug)
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", slug, "a@b.com", PlanType.Trial));

        result.ShouldHaveValidationErrorFor(x => x.Slug);
    }

    [Theory]
    [InlineData("valid-slug")]
    [InlineData("sunrise-pg-pune")]
    [InlineData("abc123")]
    [InlineData("a")]
    public void Validate_ValidSlugFormats_Pass(string slug)
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", slug, "a@b.com", PlanType.Trial));

        result.ShouldNotHaveValidationErrorFor(x => x.Slug);
    }

    // ────────────────────────────────────────────────────────────────────────
    // EMAIL RULES
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Validate_InvalidEmail_ReturnsError()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", "slug", "not-an-email", PlanType.Trial));

        result.ShouldHaveValidationErrorFor(x => x.ContactEmail);
    }

    [Fact]
    public void Validate_EmptyEmail_ReturnsError()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", "slug", "", PlanType.Trial));

        result.ShouldHaveValidationErrorFor(x => x.ContactEmail);
    }

    // ────────────────────────────────────────────────────────────────────────
    // PHONE RULES (optional)
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Validate_PhoneTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", "slug", "a@b.com", PlanType.Trial, new string('1', 21)));

        result.ShouldHaveValidationErrorFor(x => x.ContactPhone);
    }

    [Fact]
    public void Validate_NullPhone_Passes()
    {
        var result = _validator.TestValidate(new CreateTenantCommand(
            "Name", "slug", "a@b.com", PlanType.Trial, null));

        result.ShouldNotHaveValidationErrorFor(x => x.ContactPhone);
    }
}
