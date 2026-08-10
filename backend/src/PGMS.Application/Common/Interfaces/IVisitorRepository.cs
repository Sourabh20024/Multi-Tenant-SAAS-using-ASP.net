using PGMS.Domain.Entities.Visitors;
using PGMS.Domain.Enums;

namespace PGMS.Application.Common.Interfaces;

public interface IVisitorRepository
{
    // Visitor CRUD
    Task<Visitor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Visitor?> GetVisitorByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Visitor> Items, int TotalCount)> GetPagedVisitorsAsync(
        int page,
        int pageSize,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);
    void AddVisitor(Visitor visitor);

    // Blacklist
    Task<VisitorBlacklist?> GetBlacklistByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<VisitorBlacklist> Items, int TotalCount)> GetPagedBlacklistAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    void AddBlacklist(VisitorBlacklist entry);

    // Visit CRUD
    Task<VisitorVisit?> GetVisitByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<VisitorVisit> Items, int TotalCount)> GetPagedVisitsAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        Guid? propertyId = null,
        VisitStatus? status = null,
        CancellationToken cancellationToken = default);
    void AddVisit(VisitorVisit visit);

    // Pass
    Task<VisitorPass?> GetPassByCodeAsync(string passCode, CancellationToken cancellationToken = default);
    Task<VisitorPass?> GetPassByVisitIdAsync(Guid visitId, CancellationToken cancellationToken = default);
    void AddPass(VisitorPass pass);
}
