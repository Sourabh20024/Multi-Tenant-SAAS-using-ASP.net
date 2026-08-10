using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET PROPERTY BY ID
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Returns the full detail of a property including floor → room → bed hierarchy.</summary>
public sealed record GetPropertyByIdQuery(Guid PropertyId) : IRequest<Result<PropertyDetailDto>>;

public sealed class GetPropertyByIdQueryHandler(
    IPropertyRepository propertyRepository)
    : IRequestHandler<GetPropertyByIdQuery, Result<PropertyDetailDto>>
{
    public async Task<Result<PropertyDetailDto>> Handle(GetPropertyByIdQuery request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetWithHierarchyAsync(request.PropertyId, cancellationToken);
        if (property is null)
        {
            var existsGlobally = await propertyRepository.GetByIdIgnoreFiltersAsync(request.PropertyId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this property is forbidden.");

            return Result<PropertyDetailDto>.Failure("Property not found.");
        }

        var floors = property.Floors.OrderBy(f => f.FloorNumber).Select(f =>
        {
            var rooms = f.Rooms.OrderBy(r => r.RoomNumber).Select(r =>
            {
                var occupiedBeds = r.Beds.Count(b => b.Status == BedStatus.Occupied);
                var bedDtos = r.Beds.Select(b => new BedDto(
                    b.Id, b.BedLabel, b.Status, b.IsAvailable, b.RoomId, b.PropertyId, r.RoomNumber)).ToList();

                return new RoomSummaryDto(
                    r.Id, r.RoomNumber, r.RoomType, r.Capacity, r.MonthlyRent,
                    r.Status, occupiedBeds, r.Capacity - occupiedBeds, bedDtos);
            }).ToList();

            return new FloorDto(f.Id, f.FloorNumber, f.FloorName, f.PropertyId, rooms.Count, rooms);
        }).ToList();

        return Result<PropertyDetailDto>.Success(new(
            property.Id, property.Name, property.Address, property.City, property.State,
            property.PinCode, property.ContactPhone, property.Description,
            property.TotalFloors, property.Status, property.IsActive,
            property.CreatedAt, floors));
    }
}
