using PGMS.Domain.Common;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Staff;

public class StaffShift : BaseAuditableEntity
{
    public Guid PropertyId { get; private set; }
    public Guid StaffId { get; private set; }
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public ShiftStatus Status { get; private set; } = ShiftStatus.Scheduled;
    public string? Notes { get; private set; }

    // Navigation
    public Property Property { get; private set; } = default!;
    public StaffProfile Staff { get; private set; } = default!;

    // EF Core constructor
    private StaffShift() { }

    public static StaffShift Create(
        Guid propertyId,
        Guid staffId,
        DateTime startTime,
        DateTime endTime,
        string? notes = null,
        Guid? tenantId = null)
    {
        if (endTime <= startTime)
            throw new ArgumentException("Shift EndTime must be after StartTime.");

        return new StaffShift
        {
            Id = Guid.NewGuid(),
            PropertyId = propertyId,
            StaffId = staffId,
            StartTime = startTime,
            EndTime = endTime,
            Status = ShiftStatus.Scheduled,
            Notes = notes?.Trim(),
            TenantId = tenantId
        };
    }

    public void UpdateStatus(ShiftStatus status)
    {
        Status = status;
    }

    public void UpdateTime(DateTime startTime, DateTime endTime)
    {
        if (endTime <= startTime)
            throw new ArgumentException("Shift EndTime must be after StartTime.");

        StartTime = startTime;
        EndTime = endTime;
    }

    public void UpdateNotes(string? notes)
    {
        Notes = notes?.Trim();
    }
}
