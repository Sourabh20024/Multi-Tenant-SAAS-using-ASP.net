using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Auth.DTOs;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Auth.Queries;

// ──────────────────────────────────────────────────────────────────────────────
// GET PROFILE
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetProfileQuery(Guid UserId) : IRequest<Result<UserProfileDto>>;

public sealed class GetProfileQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetProfileQuery, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(GetProfileQuery request, CancellationToken cancellationToken)
        => await identityService.GetProfileAsync(request.UserId, cancellationToken);
}

// ──────────────────────────────────────────────────────────────────────────────
// UPDATE PROFILE
// ──────────────────────────────────────────────────────────────────────────────
public sealed record UpdateProfileCommand(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    string? ProfilePictureUrl
) : IRequest<Result>;

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    private static readonly System.Text.RegularExpressions.Regex NamePattern =
        new(@"^[a-zA-Z\s'\-]+$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex PhonePattern =
        new(@"^[6-9][0-9]{9}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();

        // First Name (optional, but if provided must satisfy all constraints)
        When(x => !string.IsNullOrEmpty(x.FirstName), () =>
        {
            RuleFor(x => x.FirstName!)
                .MinimumLength(2).WithMessage("First name must be between 2 and 50 characters.")
                .MaximumLength(50).WithMessage("First name must be between 2 and 50 characters.")
                .Matches(NamePattern).WithMessage("First name contains invalid characters.")
                .Must(v => v == v.Trim()).WithMessage("Remove extra spaces.");
        });

        // Last Name (optional, but if provided must satisfy all constraints)
        When(x => !string.IsNullOrEmpty(x.LastName), () =>
        {
            RuleFor(x => x.LastName!)
                .MinimumLength(2).WithMessage("Last name must be between 2 and 50 characters.")
                .MaximumLength(50).WithMessage("Last name must be between 2 and 50 characters.")
                .Matches(NamePattern).WithMessage("Last name contains invalid characters.")
                .Must(v => v == v.Trim()).WithMessage("Remove extra spaces.");
        });

        // Phone Number (optional, but if provided must be a valid Indian mobile number)
        When(x => !string.IsNullOrEmpty(x.PhoneNumber), () =>
        {
            RuleFor(x => x.PhoneNumber!)
                .Must(v => v.All(char.IsDigit)).WithMessage("Phone number can only contain digits.")
                .Length(10).WithMessage("Enter a valid 10-digit phone number.")
                .Matches(PhonePattern).WithMessage("Enter a valid Indian mobile number.");
        });
    }
}

public sealed class UpdateProfileCommandHandler(IIdentityService identityService)
    : IRequestHandler<UpdateProfileCommand, Result>
{
    public async Task<Result> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
        => await identityService.UpdateProfileAsync(
            request.UserId, request.FirstName, request.LastName,
            request.PhoneNumber, request.ProfilePictureUrl, cancellationToken);
}
