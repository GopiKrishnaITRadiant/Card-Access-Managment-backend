using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace CardAccessManagement.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DatabaseFacade Database { get; }
    DbSet<AppUser> AppUsers { get; }
    DbSet<Category> Categories { get; }
    DbSet<Company> Companies { get; }
    DbSet<Department> Departments { get; }
    DbSet<Designation> Designations { get; }
    DbSet<Holiday> Holidays { get; }
    DbSet<HolidayGroup> HolidayGroups { get; }
    DbSet<PunchLog> PunchLogs { get; }
    DbSet<ShiftGroup> ShiftGroups { get; }
    DbSet<ShiftRoster> ShiftRosters { get; }
    DbSet<Device> Devices { get; }
    DbSet<DeviceJob> DeviceJobs { get; }
    DbSet<DeviceUser> DeviceUsers { get; }
    DbSet<global::CardAccessManagement.Domain.Entities.Employee> Employees { get; }
    DbSet<EmployeeCard> EmployeeCards { get; }
    DbSet<EmploymentType> EmploymentTypes { get; }
    DbSet<Grade> Grades { get; }
    DbSet<Location> Locations { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Team> Teams { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
