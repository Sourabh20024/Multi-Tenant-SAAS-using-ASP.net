using FluentAssertions;
using FluentValidation.TestHelper;
using PGMS.Application.Features.Resident.Commands;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Resident;

/// <summary>
/// Unit tests for RegisterResidentCommandValidator.
/// </summary>
public sealed class RegisterResidentValidatorTests
{
    private readonly RegisterResidentCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_PassesAllRules()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyFullName_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.FullName)
            .WithErrorMessage("Full name is required.");
    }

    [Fact]
    public void Validate_FullNameTooShort_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ab", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.FullName)
            .WithErrorMessage("Full name must be at least 3 characters.");
    }

    [Fact]
    public void Validate_FullNameTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            new string('A', 151), "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.FullName)
            .WithErrorMessage("Full name cannot exceed 150 characters.");
    }

    [Fact]
    public void Validate_InvalidEmail_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "invalid-email", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("A valid email address is required.");
    }

    [Fact]
    public void Validate_EmptyMobileNumber_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.MobileNumber)
            .WithErrorMessage("Mobile number is required.");
    }

    [Fact]
    public void Validate_MobileNumberTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", new string('1', 21), DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.MobileNumber)
            .WithErrorMessage("Mobile number cannot exceed 20 characters.");
    }

    [Fact]
    public void Validate_FutureDateOfBirth_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddDays(1),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.DateOfBirth)
            .WithErrorMessage("Date of birth must be in the past.");
    }

    [Fact]
    public void Validate_EmptyGovernmentIdNumber_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.GovernmentIdNumber)
            .WithErrorMessage("Government ID number is required.");
    }

    [Fact]
    public void Validate_GovernmentIdNumberTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, new string('9', 51), "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.GovernmentIdNumber)
            .WithErrorMessage("Government ID number cannot exceed 50 characters.");
    }

    [Fact]
    public void Validate_EmptyAddress_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", ""));

        result.ShouldHaveValidationErrorFor(x => x.Address)
            .WithErrorMessage("Address is required.");
    }

    [Fact]
    public void Validate_AddressTooLong_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", new string('A', 501)));

        result.ShouldHaveValidationErrorFor(x => x.Address)
            .WithErrorMessage("Address cannot exceed 500 characters.");
    }

    [Fact]
    public void Validate_EmptyEmail_ReturnsError()
    {
        var result = _validator.TestValidate(new RegisterResidentCommand(
            "Ravi Kumar", "", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St"));

        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("Email address is required.");
    }
}
