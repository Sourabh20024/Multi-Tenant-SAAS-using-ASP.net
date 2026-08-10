using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Staff;

public class StaffProfile : BaseAuditableEntity
{
    public Guid UserId { get; private set; }
    public StaffRole Role { get; private set; }
    public string? Specialization { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Navigation
    public ApplicationUser User { get; private set; } = default!;

    private readonly List<StaffShift> _shifts = [];
    public IReadOnlyCollection<StaffShift> Shifts => _shifts.AsReadOnly();

    private readonly List<StaffLeave> _leaves = [];
    public IReadOnlyCollection<StaffLeave> Leaves => _leaves.AsReadOnly();

    // EF Core constructor
    private StaffProfile() { }

    public static StaffProfile Create(Guid userId, StaffRole role, string? specialization = null, Guid? tenantId = null)
    {
        return new StaffProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Role = role,
            Specialization = specialization?.Trim(),
            IsActive = true,
            TenantId = tenantId
        };
    }

    public void Update(StaffRole role, string? specialization, bool isActive)
    {
        Role = role;
        Specialization = specialization?.Trim();
        IsActive = isActive;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }
}
