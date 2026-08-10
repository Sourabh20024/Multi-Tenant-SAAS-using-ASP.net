using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Tenants.Queries.GetCurrentTenant;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Tenants.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// UPDATE TENANT SETTINGS
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Updates editable settings for the current authenticated user's tenant.
/// Only PgOwner or SuperAdmin may update settings.
/// Slug is NOT changeable via this command.
/// </summary>
public sealed record UpdateTenantSettingsCommand(
    string Name,
    string TimeZone,
    string CurrencyCode,
    string? ContactPhone = null,
    string? LogoUrl = null
) : IRequest<Result<TenantDto>>;

public sealed class UpdateTenantSettingsCommandValidator : AbstractValidator<UpdateTenantSettingsCommand>
{
    public UpdateTenantSettingsCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MaximumLength(200);

        RuleFor(x => x.TimeZone)
            .NotEmpty().MaximumLength(100)
            .Must(tz => TimeZoneInfo.GetSystemTimeZones().Any(t => t.Id == tz) ||
                        tz.Contains('/')) // Accept IANA format too
            .WithMessage("TimeZone must be a valid IANA or system time zone identifier (e.g. 'Asia/Kolkata').");

        RuleFor(x => x.CurrencyCode)
            .NotEmpty().Length(3).Matches(@"^[A-Z]{3}$")
            .WithMessage("CurrencyCode must be a 3-letter ISO 4217 code (e.g. 'INR').");

        RuleFor(x => x.ContactPhone)
            .MaximumLength(20).When(x => x.ContactPhone is not null);

        RuleFor(x => x.LogoUrl)
            .MaximumLength(2048)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .When(x => x.LogoUrl is not null)
            .WithMessage("LogoUrl must be a valid absolute URL.");
    }
}

public sealed class UpdateTenantSettingsCommandHandler(
    ITenantRepository tenantRepository,
    ICurrentTenantService currentTenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateTenantSettingsCommand, Result<TenantDto>>
{
    public async Task<Result<TenantDto>> Handle(UpdateTenantSettingsCommand request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantService.GetRequiredTenantId();

        var tenant = await tenantRepository.GetByIdAsync(tenantId, cancellationToken);
        if (tenant is null)
            return Result<TenantDto>.Failure("Tenant not found.");

        tenant.UpdateSettings(
            request.Name,
            request.ContactPhone,
            request.LogoUrl,
            request.TimeZone,
            request.CurrencyCode);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TenantDto>.Success(new TenantDto(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.ContactEmail,
            tenant.ContactPhone,
            tenant.LogoUrl,
            tenant.TimeZone,
            tenant.CurrencyCode,
            tenant.Status,
            tenant.IsActive,
            tenant.CreatedAt));
    }
}
