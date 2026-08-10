using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// UPDATE PROPERTY
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Updates the details of an existing property owned by the current tenant.</summary>
public sealed record UpdatePropertyCommand(
    Guid PropertyId,
    string Name,
    string Address,
    string City,
    string State,
    string PinCode,
    int TotalFloors,
    string? ContactPhone = null,
    string? Description = null
) : IRequest<Result<PropertySummaryDto>>;

public sealed class UpdatePropertyCommandValidator : AbstractValidator<UpdatePropertyCommand>
{
    public UpdatePropertyCommandValidator()
    {
        RuleFor(x => x.PropertyId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty().MaximumLength(200);

        RuleFor(x => x.Address)
            .NotEmpty().MaximumLength(500);

        RuleFor(x => x.City)
            .NotEmpty().MaximumLength(100);

        RuleFor(x => x.State)
            .NotEmpty().MaximumLength(100);

        RuleFor(x => x.PinCode)
            .NotEmpty().MaximumLength(20);

        RuleFor(x => x.TotalFloors)
            .GreaterThan(0);

        RuleFor(x => x.ContactPhone)
            .MaximumLength(20).When(x => x.ContactPhone is not null);

        RuleFor(x => x.Description)
            .MaximumLength(1000).When(x => x.Description is not null);
    }
}

public sealed class UpdatePropertyCommandHandler(
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePropertyCommand, Result<PropertySummaryDto>>
{
    public async Task<Result<PropertySummaryDto>> Handle(UpdatePropertyCommand request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property is null)
        {
            var existsGlobally = await propertyRepository.GetByIdIgnoreFiltersAsync(request.PropertyId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this property is forbidden.");

            return Result<PropertySummaryDto>.Failure("Property not found.");
        }

        property.UpdateDetails(
            request.Name,
            request.Address,
            request.City,
            request.State,
            request.PinCode,
            request.TotalFloors,
            request.ContactPhone,
            request.Description);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PropertySummaryDto>.Success(new(
            property.Id, property.Name, property.City, property.State,
            property.TotalFloors, property.Status, property.IsActive, property.CreatedAt, 0, 0));
    }
}
