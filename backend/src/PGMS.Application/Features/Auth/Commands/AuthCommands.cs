using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Auth.DTOs;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Auth.Commands;

// ──────────────────────────────────────────────────────────────────────────────
// REGISTER
// ──────────────────────────────────────────────────────────────────────────────
public sealed record RegisterCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string PhoneNumber,
    string Role,
    Guid? TenantId = null
) : IRequest<Result<AuthResponse>>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    // Shared regex for names: letters, spaces, hyphens, apostrophes
    private static readonly System.Text.RegularExpressions.Regex NamePattern =
        new(@"^[a-zA-Z\s'\-]+$", System.Text.RegularExpressions.RegexOptions.Compiled);
    // Phone: exactly 10 digits starting with 6, 7, 8, or 9
    private static readonly System.Text.RegularExpressions.Regex PhonePattern =
        new(@"^[6-9][0-9]{9}$", System.Text.RegularExpressions.RegexOptions.Compiled);
    // Password: at least one special character
    private static readonly System.Text.RegularExpressions.Regex SpecialCharPattern =
        new(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?`~]", System.Text.RegularExpressions.RegexOptions.Compiled);

    public RegisterCommandValidator()
    {
        // First Name
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MinimumLength(2).WithMessage("First name must be between 2 and 50 characters.")
            .MaximumLength(50).WithMessage("First name must be between 2 and 50 characters.")
            .Matches(NamePattern).WithMessage("First name contains invalid characters.")
            .Must(v => v == v.Trim()).WithMessage("Remove extra spaces.");

        // Last Name
        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MinimumLength(2).WithMessage("Last name must be between 2 and 50 characters.")
            .MaximumLength(50).WithMessage("Last name must be between 2 and 50 characters.")
            .Matches(NamePattern).WithMessage("Last name contains invalid characters.")
            .Must(v => v == v.Trim()).WithMessage("Remove extra spaces.");

        // Phone Number
        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .Must(v => v != null && v.All(char.IsDigit)).WithMessage("Phone number can only contain digits.")
            .Length(10).WithMessage("Enter a valid 10-digit phone number.")
            .Matches(PhonePattern).WithMessage("Enter a valid Indian mobile number.");

        // Email
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(100).WithMessage("Email address is too long.");

        // Password
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .MaximumLength(64).WithMessage("Password cannot exceed 64 characters.")
            .Matches(@"[A-Z]").WithMessage("Include at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Include at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Include at least one number.")
            .Matches(SpecialCharPattern).WithMessage("Include at least one special character.")
            .Must(v => !v.Contains(' ')).WithMessage("Password cannot contain spaces.");

        RuleFor(x => x.Role).NotEmpty();
    }
}

public sealed class RegisterCommandHandler(IIdentityService identityService)
    : IRequestHandler<RegisterCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(RegisterCommand request, CancellationToken cancellationToken)
        => await identityService.RegisterAsync(
            request.Email, request.Password, request.FirstName, request.LastName,
            request.PhoneNumber, request.Role, request.TenantId, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// LOGIN
// ──────────────────────────────────────────────────────────────────────────────
public sealed record LoginCommand(
    string Email,
    string Password,
    string? DeviceInfo = null,
    string? IpAddress = null
) : IRequest<Result<AuthResponse>>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler(IIdentityService identityService)
    : IRequestHandler<LoginCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
        => await identityService.LoginAsync(
            request.Email, request.Password, request.DeviceInfo, request.IpAddress, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// REFRESH TOKEN
// ──────────────────────────────────────────────────────────────────────────────
public sealed record RefreshTokenCommand(
    string AccessToken,
    string RefreshToken,
    string? DeviceInfo = null,
    string? IpAddress = null
) : IRequest<Result<AuthResponse>>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.AccessToken).NotEmpty();
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenCommandHandler(IIdentityService identityService)
    : IRequestHandler<RefreshTokenCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        => await identityService.RefreshTokenAsync(
            request.AccessToken, request.RefreshToken, request.DeviceInfo, request.IpAddress, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// REVOKE TOKEN
// ──────────────────────────────────────────────────────────────────────────────
public sealed record RevokeTokenCommand(string RefreshToken) : IRequest<Result>;

public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator() => RuleFor(x => x.RefreshToken).NotEmpty();
}

public sealed class RevokeTokenCommandHandler(IIdentityService identityService)
    : IRequestHandler<RevokeTokenCommand, Result>
{
    public async Task<Result> Handle(RevokeTokenCommand request, CancellationToken cancellationToken)
        => await identityService.RevokeTokenAsync(request.RefreshToken, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// FORGOT PASSWORD
// ──────────────────────────────────────────────────────────────────────────────
public sealed record ForgotPasswordCommand(string Email) : IRequest<Result>;

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress();
}

public sealed class ForgotPasswordCommandHandler(IIdentityService identityService)
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
        => await identityService.ForgotPasswordAsync(request.Email, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// RESET PASSWORD
// ──────────────────────────────────────────────────────────────────────────────
public sealed record ResetPasswordCommand(string Token, string NewPassword, string ConfirmPassword) : IRequest<Result>;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    private static readonly System.Text.RegularExpressions.Regex SpecialCharPattern =
        new(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?`~]", System.Text.RegularExpressions.RegexOptions.Compiled);

    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .MaximumLength(64).WithMessage("Password cannot exceed 64 characters.")
            .Matches(@"[A-Z]").WithMessage("Include at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Include at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Include at least one number.")
            .Matches(SpecialCharPattern).WithMessage("Include at least one special character.")
            .Must(v => !v.Contains(' ')).WithMessage("Password cannot contain spaces.");
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match.");
    }
}

public sealed class ResetPasswordCommandHandler(IIdentityService identityService)
    : IRequestHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        => await identityService.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// VERIFY EMAIL
// ──────────────────────────────────────────────────────────────────────────────
public sealed record VerifyEmailCommand(string Token) : IRequest<Result>;

public sealed class VerifyEmailCommandValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator() => RuleFor(x => x.Token).NotEmpty();
}

public sealed class VerifyEmailCommandHandler(IIdentityService identityService)
    : IRequestHandler<VerifyEmailCommand, Result>
{
    public async Task<Result> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
        => await identityService.VerifyEmailAsync(request.Token, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// CHANGE PASSWORD
// ──────────────────────────────────────────────────────────────────────────────
public sealed record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword) : IRequest<Result>;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    private static readonly System.Text.RegularExpressions.Regex SpecialCharPattern =
        new(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?`~]", System.Text.RegularExpressions.RegexOptions.Compiled);

    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Password is required.");
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .MaximumLength(64).WithMessage("Password cannot exceed 64 characters.")
            .Matches(@"[A-Z]").WithMessage("Include at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Include at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Include at least one number.")
            .Matches(SpecialCharPattern).WithMessage("Include at least one special character.")
            .Must(v => !v.Contains(' ')).WithMessage("Password cannot contain spaces.");
    }
}

public sealed class ChangePasswordCommandHandler(IIdentityService identityService)
    : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        => await identityService.ChangePasswordAsync(request.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);
}
