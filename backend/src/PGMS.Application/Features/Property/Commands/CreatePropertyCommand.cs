using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// CREATE PROPERTY
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Creates a new Property for the current tenant.
/// TenantId is resolved from JWT — never from the request body.
/// </summary>
public sealed record CreatePropertyCommand(
    string Name,
    string Address,
    string City,
    string State,
    string PinCode,
    int TotalFloors,
    string? ContactPhone = null,
    string? Description = null
) : IRequest<Result<PropertySummaryDto>>;

public sealed class CreatePropertyCommandValidator : AbstractValidator<CreatePropertyCommand>
{
    public CreatePropertyCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Property name is required.")
            .MaximumLength(200).WithMessage("Name cannot exceed 200 characters.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Address is required.")
            .MaximumLength(500).WithMessage("Address cannot exceed 500 characters.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required.")
            .MaximumLength(100).WithMessage("City cannot exceed 100 characters.");

        RuleFor(x => x.State)
            .NotEmpty().WithMessage("State is required.")
            .MaximumLength(100).WithMessage("State cannot exceed 100 characters.");

        RuleFor(x => x.PinCode)
            .NotEmpty().WithMessage("PIN code is required.")
            .MaximumLength(20).WithMessage("PIN code cannot exceed 20 characters.");

        RuleFor(x => x.TotalFloors)
            .GreaterThan(0).WithMessage("Total floors must be at least 1.");

        RuleFor(x => x.ContactPhone)
            .MaximumLength(20).When(x => x.ContactPhone is not null);

        RuleFor(x => x.Description)
            .MaximumLength(1000).When(x => x.Description is not null);
    }
}

public sealed class CreatePropertyCommandHandler(
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePropertyCommand, Result<PropertySummaryDto>>
{
    public async Task<Result<PropertySummaryDto>> Handle(CreatePropertyCommand request, CancellationToken cancellationToken)
    {
        if (await propertyRepository.ExistsWithNameAsync(request.Name, cancellationToken))
            return Result<PropertySummaryDto>.Failure($"A property named '{request.Name}' already exists.");

        var property = Domain.Entities.Properties.Property.Create(
            request.Name,
            request.Address,
            request.City,
            request.State,
            request.PinCode,
            request.TotalFloors,
            request.ContactPhone,
            request.Description);

        propertyRepository.Add(property);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PropertySummaryDto>.Success(MapToSummary(property));
    }

    private static PropertySummaryDto MapToSummary(Domain.Entities.Properties.Property p) => new(
        p.Id, p.Name, p.City, p.State, p.TotalFloors, p.Status, p.IsActive, p.CreatedAt, 0, 0);
}
