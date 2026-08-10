using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PGMS.Domain.Entities.Complaints;
using PGMS.Domain.Enums;
using PGMS.Application.Features.Complaint.Dtos;

namespace PGMS.Application.Common.Interfaces;

public interface IComplaintRepository
{
    Task<Complaint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Complaint?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task<(IReadOnlyList<Complaint> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        Guid? residentId = null,
        ComplaintStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberAsync(string complaintNumber, CancellationToken cancellationToken = default);
    Task<int> GetCountByStatusAsync(ComplaintStatus status, CancellationToken cancellationToken = default);
    Task<string> GetNextComplaintNumberAsync(CancellationToken cancellationToken = default);
    Task<ComplaintStatsDto> GetStatsAsync(Guid? propertyId, Guid? residentId, CancellationToken cancellationToken = default);

    void Add(Complaint complaint);
}
