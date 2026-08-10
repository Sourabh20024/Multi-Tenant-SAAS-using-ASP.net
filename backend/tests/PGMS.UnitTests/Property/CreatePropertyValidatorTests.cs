using FluentAssertions;
using FluentValidation.TestHelper;
using PGMS.Application.Features.Property.Commands;

namespace PGMS.UnitTests.Property;

/// <summary>
/// Unit tests for CreatePropertyCommandValidator.
/// </summary>
public sealed class CreatePropertyValidatorTests
{
    private readonly CreatePropertyCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_PassesAllRules()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", "411001", 3, "+919988776655", "Premium PG"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyName_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "", "123 Main St", "Pune", "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Property name is required.");
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            new string('A', 201), "123 Main St", "Pune", "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Name cannot exceed 200 characters.");
    }

    [Fact]
    public void Validate_EmptyAddress_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "", "Pune", "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.Address)
            .WithErrorMessage("Address is required.");
    }

    [Fact]
    public void Validate_AddressTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", new string('A', 501), "Pune", "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.Address)
            .WithErrorMessage("Address cannot exceed 500 characters.");
    }

    [Fact]
    public void Validate_EmptyCity_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "", "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.City)
            .WithErrorMessage("City is required.");
    }

    [Fact]
    public void Validate_CityTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", new string('A', 101), "Maharashtra", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.City)
            .WithErrorMessage("City cannot exceed 100 characters.");
    }

    [Fact]
    public void Validate_EmptyState_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "", "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.State)
            .WithErrorMessage("State is required.");
    }

    [Fact]
    public void Validate_StateTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", new string('A', 101), "411001", 3));

        result.ShouldHaveValidationErrorFor(x => x.State)
            .WithErrorMessage("State cannot exceed 100 characters.");
    }

    [Fact]
    public void Validate_EmptyPinCode_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", "", 3));

        result.ShouldHaveValidationErrorFor(x => x.PinCode)
            .WithErrorMessage("PIN code is required.");
    }

    [Fact]
    public void Validate_PinCodeTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", new string('1', 21), 3));

        result.ShouldHaveValidationErrorFor(x => x.PinCode)
            .WithErrorMessage("PIN code cannot exceed 20 characters.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5)]
    public void Validate_InvalidTotalFloors_ReturnsError(int totalFloors)
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", "411001", totalFloors));

        result.ShouldHaveValidationErrorFor(x => x.TotalFloors)
            .WithErrorMessage("Total floors must be at least 1.");
    }

    [Fact]
    public void Validate_ContactPhoneTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", "411001", 3, new string('9', 21)));

        result.ShouldHaveValidationErrorFor(x => x.ContactPhone);
    }

    [Fact]
    public void Validate_DescriptionTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new CreatePropertyCommand(
            "Sunrise PG", "123 Main St", "Pune", "Maharashtra", "411001", 3, "+91998", new string('D', 1001)));

        result.ShouldHaveValidationErrorFor(x => x.Description);
    }
}
