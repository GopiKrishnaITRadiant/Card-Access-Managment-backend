using CardAccessManagement.Domain.Common;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Domain.Entities;

public class Employee : BaseAuditableEntity
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public int? DesignationId { get; set; }
    public Designation? Designation { get; set; }

    public int? GradeId { get; set; }
    public Grade? Grade { get; set; }

    public int? LocationId { get; set; }
    public Location? Location { get; set; }

    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    public int EmploymentTypeId { get; set; }
    public EmploymentType EmploymentType { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int HolidayGroupId { get; set; }
    public HolidayGroup HolidayGroup { get; set; } = null!;

    public int ShiftGroupId { get; set; }
    public ShiftGroup ShiftGroup { get; set; } = null!;

    public int ShiftRosterId { get; set; }
    public ShiftRoster ShiftRoster { get; set; } = null!;

    public Gender Gender { get; set; }
    public DateOnly DateOfJoining { get; set; }
    public DateOnly? DateOfConfirmation { get; set; }
    public DateOnly? DateOfResigning { get; set; }
    public string Status { get; set; } = "Working";

    public string? PhotoBlobPath { get; set; }
    public EmployeeSource Source { get; set; } = EmployeeSource.Manual;

    public int? ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<EmployeeCard> Cards { get; set; } = new List<EmployeeCard>();
    public ICollection<DeviceUser> DeviceUsers { get; set; } = new List<DeviceUser>();
}
