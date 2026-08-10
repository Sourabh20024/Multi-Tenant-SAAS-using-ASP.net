using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// CREATE FLOOR
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Adds a new floor to an existing property.</summary>
public sealed record CreateFloorCommand(
    Guid PropertyId,
    int FloorNumber,
    string FloorName
) : IRequest<Result<FloorDto>>;

public sealed class CreateFloorCommandValidator : AbstractValidator<CreateFloorCommand>
{
    public CreateFloorCommandValidator()
    {
        RuleFor(x => x.PropertyId).NotEmpty();

        RuleFor(x => x.FloorNumber)
            .GreaterThanOrEqualTo(0).WithMessage("Floor number must be 0 (Ground) or higher.");

        RuleFor(x => x.FloorName)
            .NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateFloorCommandHandler(
    IPropertyRepository propertyRepository,
    IFloorRepository floorRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateFloorCommand, Result<FloorDto>>
{
    public async Task<Result<FloorDto>> Handle(CreateFloorCommand request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property is null)
            return Result<FloorDto>.Failure("Property not found.");

        if (await floorRepository.ExistsWithNumberAsync(request.PropertyId, request.FloorNumber, cancellationToken))
            return Result<FloorDto>.Failure($"Floor {request.FloorNumber} already exists on this property.");

        var floor = Domain.Entities.Properties.Floor.Create(request.PropertyId, request.FloorNumber, request.FloorName);
        floorRepository.Add(floor);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<FloorDto>.Success(new(floor.Id, floor.FloorNumber, floor.FloorName, floor.PropertyId, 0, null));
    }
}
