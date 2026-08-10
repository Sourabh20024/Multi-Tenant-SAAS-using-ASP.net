using PGMS.Domain.Entities.Staff;
using PGMS.Domain.Enums;

namespace PGMS.Application.Common.Interfaces;

public interface IStaffRepository
{
    // Profile CRUD
    Task<StaffProfile?> GetProfileByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<StaffProfile?> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<StaffProfile> Items, int TotalCount)> GetPagedProfilesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    void AddProfile(StaffProfile profile);

    // Shift CRUD
    Task<StaffShift?> GetShiftByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<StaffShift> Items, int TotalCount)> GetPagedShiftsAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        Guid? staffId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);
    void AddShift(StaffShift shift);
    Task<bool> HasOverlapAsync(
        Guid staffId,
        DateTime start,
        DateTime end,
        Guid? excludeShiftId = null,
        CancellationToken cancellationToken = default);

    // Leave CRUD
    Task<StaffLeave?> GetLeaveByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<StaffLeave> Items, int TotalCount)> GetPagedLeavesAsync(
        int page,
        int pageSize,
        Guid? staffId = null,
        LeaveApprovalStatus? status = null,
        CancellationToken cancellationToken = default);
    void AddLeave(StaffLeave leave);
}
