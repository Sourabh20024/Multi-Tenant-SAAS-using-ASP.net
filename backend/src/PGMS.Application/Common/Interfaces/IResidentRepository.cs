using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Resident aggregate.
/// </summary>
public interface IResidentRepository
{
    /// <summary>Returns a resident by their primary key, or null if not found.</summary>
    Task<Resident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a resident with their full details (Documents, EmergencyContacts, Stays).</summary>
    Task<Resident?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a paged list of residents, optionally filtered.</summary>
    Task<(IReadOnlyList<Resident> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        ResidentStatus? status = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns true if a resident with the given mobile number already exists for this tenant.</summary>
    Task<bool> ExistsWithMobileAsync(string mobileNumber, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a resident with the given government ID already exists for this tenant.</summary>
    Task<bool> ExistsWithGovernmentIdAsync(string governmentIdNumber, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a resident with the given mobile number already exists, excluding a specific resident.</summary>
    Task<bool> ExistsWithMobileExcludingAsync(string mobileNumber, Guid excludeResidentId, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a resident with the given government ID already exists, excluding a specific resident.</summary>
    Task<bool> ExistsWithGovernmentIdExcludingAsync(string governmentIdNumber, Guid excludeResidentId, CancellationToken cancellationToken = default);

    /// <summary>Gets all stays with property, room, and bed details for a resident.</summary>
    Task<IReadOnlyList<ResidentStayDto>> GetStaysHistoryAsync(Guid residentId, CancellationToken cancellationToken = default);

    /// <summary>Gets active stays with property, room, and bed details for a list of residents.</summary>
    Task<IReadOnlyList<ResidentStayDto>> GetActiveStaysForResidentsAsync(IEnumerable<Guid> residentIds, CancellationToken cancellationToken = default);

    /// <summary>Returns a resident by their mobile number, or null if not found.</summary>
    Task<Resident?> GetByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Resident to the change tracker.</summary>
    void Add(Resident resident);

    /// <summary>Returns a resident ignoring global tenant filters. Used for ownership validation.</summary>
    Task<Resident?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a resident by their email, or null if not found.</summary>
    Task<Resident?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
