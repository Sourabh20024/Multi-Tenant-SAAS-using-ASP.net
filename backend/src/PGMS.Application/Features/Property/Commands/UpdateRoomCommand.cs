using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// UPDATE ROOM
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Updates configuration of an existing room (rent, type, capacity, amenities).</summary>
public sealed record UpdateRoomCommand(
    Guid RoomId,
    string RoomNumber,
    RoomType RoomType,
    int Capacity,
    decimal MonthlyRent,
    string? Amenities = null
) : IRequest<Result<RoomSummaryDto>>;

public sealed class UpdateRoomCommandValidator : AbstractValidator<UpdateRoomCommand>
{
    public UpdateRoomCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Capacity).GreaterThan(0);
        RuleFor(x => x.MonthlyRent).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Amenities).MaximumLength(500).When(x => x.Amenities is not null);
    }
}

public sealed class UpdateRoomCommandHandler(
    IRoomRepository roomRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateRoomCommand, Result<RoomSummaryDto>>
{
    public async Task<Result<RoomSummaryDto>> Handle(UpdateRoomCommand request, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(request.RoomId, cancellationToken);
        if (room is null)
            return Result<RoomSummaryDto>.Failure("Room not found.");

        room.UpdateDetails(request.RoomNumber, request.RoomType, request.Capacity, request.MonthlyRent, request.Amenities);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var occupiedBeds = room.Beds.Count(b => b.Status == BedStatus.Occupied);
        var bedDtos = room.Beds.Select(b => new BedDto(
            b.Id, b.BedLabel, b.Status, b.IsAvailable, b.RoomId, b.PropertyId, room.RoomNumber)).ToList();

        return Result<RoomSummaryDto>.Success(new(
            room.Id, room.RoomNumber, room.RoomType, room.Capacity,
            room.MonthlyRent, room.Status, occupiedBeds, room.Capacity - occupiedBeds, bedDtos));
    }
}
