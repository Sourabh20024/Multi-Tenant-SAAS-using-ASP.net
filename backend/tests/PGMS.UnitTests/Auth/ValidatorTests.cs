using FluentAssertions;
using FluentValidation.TestHelper;
using PGMS.Application.Features.Auth.Commands;
using PGMS.Application.Features.Auth.Queries;

namespace PGMS.UnitTests.Auth;

/// <summary>
/// Unit tests for all Auth FluentValidation validators.
/// Validators are tested in isolation — no mocks required.
/// </summary>
public sealed class ValidatorTests
{
    // ──────────────────────────────────────────────────────────────────────────
    // RegisterCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class RegisterCommandValidatorTests
    {
        private readonly RegisterCommandValidator _sut = new();

        // Valid: 10-digit Indian phone, strong password with special char
        private static RegisterCommand ValidRegister() => new(
            "user@example.com", "StrongPass1!", "Jane", "Doe", "9876543210", "Tenant");

        [Fact]
        public void ValidInput_PassesValidation()
        {
            var result = _sut.TestValidate(ValidRegister());
            result.ShouldNotHaveAnyValidationErrors();
        }

        // ── Email ─────────────────────────────────────────────────────────────
        [Theory]
        [InlineData("")]
        [InlineData("notanemail")]
        [InlineData("missing@")]
        public void InvalidEmail_FailsValidation(string email)
        {
            var cmd = ValidRegister() with { Email = email };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void Email_TooLong_FailsValidation()
        {
            var cmd = ValidRegister() with { Email = new string('a', 95) + "@b.com" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        // ── First Name ────────────────────────────────────────────────────────
        [Fact]
        public void EmptyFirstName_FailsValidation()
        {
            var cmd = ValidRegister() with { FirstName = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Fact]
        public void FirstName_TooShort_FailsValidation()
        {
            var cmd = ValidRegister() with { FirstName = "A" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Fact]
        public void FirstName_TooLong_FailsValidation()
        {
            var cmd = ValidRegister() with { FirstName = new string('A', 51) };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Theory]
        [InlineData("Jane123")]     // contains digits
        [InlineData("Jane@Doe")]    // contains special char
        public void FirstName_InvalidChars_FailsValidation(string name)
        {
            var cmd = ValidRegister() with { FirstName = name };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Fact]
        public void FirstName_LeadingSpace_FailsValidation()
        {
            var cmd = ValidRegister() with { FirstName = " Jane" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Theory]
        [InlineData("Jane")]
        [InlineData("Mary-Ann")]
        [InlineData("O'Brien")]
        [InlineData("Jean Pierre")]
        public void FirstName_Valid_PassesValidation(string name)
        {
            var cmd = ValidRegister() with { FirstName = name };
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveValidationErrorFor(x => x.FirstName);
        }

        // ── Last Name ─────────────────────────────────────────────────────────
        [Fact]
        public void EmptyLastName_FailsValidation()
        {
            var cmd = ValidRegister() with { LastName = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.LastName);
        }

        [Fact]
        public void LastName_TooShort_FailsValidation()
        {
            var cmd = ValidRegister() with { LastName = "D" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.LastName);
        }

        [Fact]
        public void LastName_TooLong_FailsValidation()
        {
            var cmd = ValidRegister() with { LastName = new string('B', 51) };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.LastName);
        }

        [Fact]
        public void LastName_InvalidChars_FailsValidation()
        {
            var cmd = ValidRegister() with { LastName = "Doe99" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.LastName);
        }

        [Fact]
        public void LastName_TrailingSpace_FailsValidation()
        {
            var cmd = ValidRegister() with { LastName = "Doe " };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.LastName);
        }

        // ── Phone Number ──────────────────────────────────────────────────────
        [Fact]
        public void EmptyPhoneNumber_FailsValidation()
        {
            var cmd = ValidRegister() with { PhoneNumber = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void PhoneNumber_NonDigits_FailsValidation()
        {
            var cmd = ValidRegister() with { PhoneNumber = "+9112345678" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void PhoneNumber_TooShort_FailsValidation()
        {
            var cmd = ValidRegister() with { PhoneNumber = "987654321" }; // 9 digits
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void PhoneNumber_TooLong_FailsValidation()
        {
            var cmd = ValidRegister() with { PhoneNumber = "98765432101" }; // 11 digits
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Theory]
        [InlineData("1234567890")] // starts with 1
        [InlineData("5234567890")] // starts with 5
        [InlineData("0234567890")] // starts with 0
        public void PhoneNumber_InvalidStart_FailsValidation(string phone)
        {
            var cmd = ValidRegister() with { PhoneNumber = phone };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Theory]
        [InlineData("6123456789")]
        [InlineData("7123456789")]
        [InlineData("8123456789")]
        [InlineData("9123456789")]
        public void PhoneNumber_Valid_PassesValidation(string phone)
        {
            var cmd = ValidRegister() with { PhoneNumber = phone };
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveValidationErrorFor(x => x.PhoneNumber);
        }

        // ── Password ──────────────────────────────────────────────────────────
        [Theory]
        [InlineData("")]                    // empty
        [InlineData("Short1!")]            // too short (7 chars)
        [InlineData("alllowercase1!")]     // no uppercase
        [InlineData("ALLUPPERCASE1!")]     // no lowercase
        [InlineData("NoDigitsHere!")]      // no digit
        [InlineData("NoSpecialChar1A")]    // no special char
        [InlineData("Has Space1!A")]       // contains space
        public void WeakPassword_FailsValidation(string password)
        {
            var cmd = ValidRegister() with { Password = password };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void Password_TooLong_FailsValidation()
        {
            var cmd = ValidRegister() with { Password = "StrongP1!" + new string('a', 56) }; // 65 chars
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void ValidPassword_PassesValidation()
        {
            var cmd = ValidRegister() with { Password = "StrongPass1!" };
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void EmptyRole_FailsValidation()
        {
            var cmd = ValidRegister() with { Role = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Role);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LoginCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class LoginCommandValidatorTests
    {
        private readonly LoginCommandValidator _sut = new();

        private static LoginCommand ValidLogin() => new("user@example.com", "anypassword");

        [Fact]
        public void ValidInput_PassesValidation()
        {
            var result = _sut.TestValidate(ValidLogin());
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("notanemail")]
        public void InvalidEmail_FailsValidation(string email)
        {
            var cmd = ValidLogin() with { Email = email };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void EmptyPassword_FailsValidation()
        {
            var cmd = ValidLogin() with { Password = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Password);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // ResetPasswordCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class ResetPasswordCommandValidatorTests
    {
        private readonly ResetPasswordCommandValidator _sut = new();

        private static ResetPasswordCommand ValidReset() => new("validtoken", "NewPass1!", "NewPass1!");

        [Fact]
        public void ValidInput_PassesValidation()
        {
            var result = _sut.TestValidate(ValidReset());
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void EmptyToken_FailsValidation()
        {
            var cmd = ValidReset() with { Token = "" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.Token);
        }

        [Theory]
        [InlineData("")]
        [InlineData("short")]
        [InlineData("alllowercase1!")]
        [InlineData("ALLUPPERCASE1!")]
        [InlineData("NoDigitsHere!")]
        [InlineData("NoSpecialChar1A")]
        [InlineData("Has Space1!A")]
        public void WeakNewPassword_FailsValidation(string password)
        {
            var cmd = ValidReset() with { NewPassword = password, ConfirmPassword = password };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.NewPassword);
        }

        [Fact]
        public void PasswordMismatch_FailsValidation()
        {
            var cmd = ValidReset() with { ConfirmPassword = "DifferentPass1!" };
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // RefreshTokenCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class RefreshTokenCommandValidatorTests
    {
        private readonly RefreshTokenCommandValidator _sut = new();

        [Fact]
        public void ValidInput_PassesValidation()
        {
            var cmd = new RefreshTokenCommand("access-token", "refresh-token");
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void EmptyAccessToken_FailsValidation()
        {
            var cmd = new RefreshTokenCommand("", "refresh-token");
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.AccessToken);
        }

        [Fact]
        public void EmptyRefreshToken_FailsValidation()
        {
            var cmd = new RefreshTokenCommand("access-token", "");
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // ForgotPasswordCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class ForgotPasswordCommandValidatorTests
    {
        private readonly ForgotPasswordCommandValidator _sut = new();

        [Fact]
        public void ValidEmail_PassesValidation()
        {
            var result = _sut.TestValidate(new ForgotPasswordCommand("user@example.com"));
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("notanemail")]
        public void InvalidEmail_FailsValidation(string email)
        {
            var result = _sut.TestValidate(new ForgotPasswordCommand(email));
            result.ShouldHaveValidationErrorFor(x => x.Email);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // VerifyEmailCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class VerifyEmailCommandValidatorTests
    {
        private readonly VerifyEmailCommandValidator _sut = new();

        [Fact]
        public void ValidToken_PassesValidation()
        {
            var result = _sut.TestValidate(new VerifyEmailCommand("valid-token-123"));
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void EmptyToken_FailsValidation()
        {
            var result = _sut.TestValidate(new VerifyEmailCommand(""));
            result.ShouldHaveValidationErrorFor(x => x.Token);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // UpdateProfileCommandValidator
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class UpdateProfileCommandValidatorTests
    {
        private readonly UpdateProfileCommandValidator _sut = new();

        [Fact]
        public void ValidInput_AllNull_PassesValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), null, null, null, null);
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void ValidInput_WithValues_PassesValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), "Jane", "Doe", "9876543210", null);
            var result = _sut.TestValidate(cmd);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void FirstName_InvalidChars_WhenProvided_FailsValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), "Jane123", null, null, null);
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Fact]
        public void FirstName_TooLong_WhenProvided_FailsValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), new string('A', 51), null, null, null);
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.FirstName);
        }

        [Fact]
        public void PhoneNumber_Invalid_WhenProvided_FailsValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), null, null, "1234567890", null); // starts with 1
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void PhoneNumber_NonDigits_WhenProvided_FailsValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.NewGuid(), null, null, "+919876543210", null);
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void EmptyUserId_FailsValidation()
        {
            var cmd = new UpdateProfileCommand(Guid.Empty, null, null, null, null);
            var result = _sut.TestValidate(cmd);
            result.ShouldHaveValidationErrorFor(x => x.UserId);
        }
    }
}
