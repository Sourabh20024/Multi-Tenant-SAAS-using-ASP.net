using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// CREATE ROOM
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Adds a new room to a floor within a property.</summary>
public sealed record CreateRoomCommand(
    Guid FloorId,
    Guid PropertyId,
    string RoomNumber,
    RoomType RoomType,
    int Capacity,
    decimal MonthlyRent,
    string? Amenities = null
) : IRequest<Result<RoomSummaryDto>>;

public sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.FloorId).NotEmpty();
        RuleFor(x => x.PropertyId).NotEmpty();

        RuleFor(x => x.RoomNumber)
            .NotEmpty().MaximumLength(20);

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Capacity must be at least 1.");

        RuleFor(x => x.MonthlyRent)
            .GreaterThanOrEqualTo(0).WithMessage("Monthly rent cannot be negative.");

        RuleFor(x => x.Amenities)
            .MaximumLength(500).When(x => x.Amenities is not null);
    }
}

public sealed class CreateRoomCommandHandler(
    IFloorRepository floorRepository,
    IRoomRepository roomRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateRoomCommand, Result<RoomSummaryDto>>
{
    public async Task<Result<RoomSummaryDto>> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        var floor = await floorRepository.GetByIdAsync(request.FloorId, cancellationToken);
        if (floor is null)
            return Result<RoomSummaryDto>.Failure("Floor not found.");

        if (await roomRepository.ExistsWithNumberAsync(request.FloorId, request.RoomNumber, cancellationToken))
            return Result<RoomSummaryDto>.Failure($"Room '{request.RoomNumber}' already exists on this floor.");

        var room = Domain.Entities.Properties.Room.Create(
            request.FloorId,
            request.PropertyId,
            request.RoomNumber,
            request.RoomType,
            request.Capacity,
            request.MonthlyRent,
            request.Amenities);

        roomRepository.Add(room);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RoomSummaryDto>.Success(new(
            room.Id, room.RoomNumber, room.RoomType, room.Capacity, room.MonthlyRent,
            room.Status, 0, room.Capacity, Array.Empty<BedDto>()));
    }
}
