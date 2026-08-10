using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Tenants.Queries.GetCurrentTenant;
using PGMS.Domain.Entities.Tenants;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Tenants.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// CREATE TENANT
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Creates a new tenant with an initial Subscription.
/// This is a SuperAdmin-only operation — tenants cannot self-create via API.
/// </summary>
public sealed record CreateTenantCommand(
    string Name,
    string Slug,
    string ContactEmail,
    PlanType PlanType,
    string? ContactPhone = null
) : IRequest<Result<TenantDto>>;

public sealed class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
{
    private static readonly System.Text.RegularExpressions.Regex SlugRegex =
        new(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public CreateTenantCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required.")
            .MaximumLength(200).WithMessage("Name cannot exceed 200 characters.");

        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Slug is required.")
            .MaximumLength(100).WithMessage("Slug cannot exceed 100 characters.")
            .Must(s => SlugRegex.IsMatch(s))
            .WithMessage("Slug must be lowercase, alphanumeric, and may contain hyphens (e.g. 'sunrise-pg-pune').");

        RuleFor(x => x.ContactEmail)
            .NotEmpty().EmailAddress().MaximumLength(256);

        RuleFor(x => x.ContactPhone)
            .MaximumLength(20).When(x => x.ContactPhone is not null);
    }
}

public sealed class CreateTenantCommandHandler(
    ITenantRepository tenantRepository,
    ISubscriptionRepository subscriptionRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<CreateTenantCommand, Result<TenantDto>>
{
    public async Task<Result<TenantDto>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        // Slug uniqueness check
        if (await tenantRepository.ExistsWithSlugAsync(request.Slug, cancellationToken))
            return Result<TenantDto>.Failure($"A tenant with slug '{request.Slug}' already exists.");

        // Create Tenant aggregate
        var tenant = Tenant.Create(
            request.Name,
            request.Slug,
            request.ContactEmail,
            request.ContactPhone);

        // Create linked Subscription (30-day trial by default for non-Enterprise)
        var startsAt = dateTimeProvider.UtcNow;
        var expiresAt = request.PlanType == PlanType.Enterprise
            ? (DateTimeOffset?)null
            : startsAt.AddDays(30);

        var subscription = Subscription.Create(tenant.Id, request.PlanType, startsAt, expiresAt);

        tenantRepository.Add(tenant);
        subscriptionRepository.Add(subscription);

        // Activate the tenant immediately
        tenant.Activate();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TenantDto>.Success(MapToDto(tenant));
    }

    private static TenantDto MapToDto(Tenant tenant) => new(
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
        tenant.CreatedAt);
}
