using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// CREATE BED
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Adds a new bed to an existing room.</summary>
public sealed record CreateBedCommand(
    Guid RoomId,
    Guid PropertyId,
    string BedLabel
) : IRequest<Result<BedDto>>;

public sealed class CreateBedCommandValidator : AbstractValidator<CreateBedCommand>
{
    public CreateBedCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.PropertyId).NotEmpty();
        RuleFor(x => x.BedLabel).NotEmpty().MaximumLength(20);
    }
}

public sealed class CreateBedCommandHandler(
    IRoomRepository roomRepository,
    IBedRepository bedRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateBedCommand, Result<BedDto>>
{
    public async Task<Result<BedDto>> Handle(CreateBedCommand request, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(request.RoomId, cancellationToken);
        if (room is null)
            return Result<BedDto>.Failure("Room not found.");

        if (await bedRepository.ExistsWithLabelAsync(request.RoomId, request.BedLabel, cancellationToken))
            return Result<BedDto>.Failure($"Bed '{request.BedLabel}' already exists in this room.");

        var bed = Domain.Entities.Properties.Bed.Create(request.RoomId, request.PropertyId, request.BedLabel);
        bedRepository.Add(bed);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BedDto>.Success(new(bed.Id, bed.BedLabel, bed.Status, bed.IsAvailable, bed.RoomId, bed.PropertyId));
    }
}
