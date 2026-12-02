using System.Reflection;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CardAccessManagement.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Designation> Designations => Set<Designation>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<HolidayGroup> HolidayGroups => Set<HolidayGroup>();
    public DbSet<PunchLog> PunchLogs => Set<PunchLog>();
    public DbSet<ShiftGroup> ShiftGroups => Set<ShiftGroup>();
    public DbSet<ShiftRoster> ShiftRosters => Set<ShiftRoster>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceJob> DeviceJobs => Set<DeviceJob>();
    public DbSet<DeviceUser> DeviceUsers => Set<DeviceUser>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeCard> EmployeeCards => Set<EmployeeCard>();
    public DbSet<EmploymentType> EmploymentTypes => Set<EmploymentType>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Location> Locations => Set<Location>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
