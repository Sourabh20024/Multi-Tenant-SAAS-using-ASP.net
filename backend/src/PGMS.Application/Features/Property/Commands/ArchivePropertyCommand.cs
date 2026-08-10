using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// ARCHIVE PROPERTY
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Soft-deactivates a property. Marks status as Inactive.
/// Does not hard-delete any data (see RULES.md Rule 4: Never hard delete business data).
/// </summary>
public sealed record ArchivePropertyCommand(Guid PropertyId) : IRequest<Result<bool>>;

public sealed class ArchivePropertyCommandValidator : AbstractValidator<ArchivePropertyCommand>
{
    public ArchivePropertyCommandValidator()
    {
        RuleFor(x => x.PropertyId).NotEmpty();
    }
}

public sealed class ArchivePropertyCommandHandler(
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ArchivePropertyCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ArchivePropertyCommand request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property is null)
        {
            var existsGlobally = await propertyRepository.GetByIdIgnoreFiltersAsync(request.PropertyId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this property is forbidden.");

            return Result<bool>.Failure("Property not found.");
        }

        property.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
