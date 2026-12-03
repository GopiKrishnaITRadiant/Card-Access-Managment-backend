using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CardAccessManagement.Infrastructure.Data.Seeding;

public sealed class MasterSeed(ApplicationDbContext context, ILogger<MasterSeed> logger):IDataSeeder
{
    public int Order => 10;
    private static readonly (string Name, bool IsActive)[] CategorySeeds =
    [
        ("Default", true)
    ];

    private static readonly (string Name, bool IsActive)[] CompanySeeds =
    [
        ("Default", true)
    ];

    private static readonly (string Name, bool IsActive)[] DepartmentSeeds =
    [
        ("Human Resources", true),
        ("IT", true),
        ("Finance", true),
        ("Operations", true)
    ];

    private static readonly (string Name, bool IsActive)[] DesignationSeeds =
    [
        ("Employee", true),
        ("HR", true),
        ("Manager", true)
    ];

    private static readonly (string Name, bool IsActive)[] EmploymentTypeSeeds =
    [
        ("Full-Time", true),
        ("Part-Time", true),
        ("Contract", true)
    ];

    private static readonly (string Name, bool IsActive)[] GradeSeeds =
    [
        ("Grade 1", true),
        ("Grade 2", true),
        ("Grade 3", true)
    ];

    private static readonly (string Name, bool IsActive)[] HolidayGroupSeeds =
    [
        ("Default", true)
    ];

    private static readonly (string Name, bool IsActive)[] LocationSeeds =
    [
        ("Hyderabad", true)
    ];

    private static readonly (string Name, bool IsActive)[] ShiftGroupSeeds =
    [
        ("Default", true)
    ];

    private static readonly (string Name, bool IsActive)[] ShiftRosterSeeds =
    [
        ("Default", true)
    ];

    private static readonly (string Name, bool IsActive)[] TeamSeeds =
    [
        ("Operations", true),
        ("SAP", true)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var addedCount = 0;

        addedCount += await AddMissingNamesAsync<Category>(
            CategorySeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Company>(
            CompanySeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Department>(
            DepartmentSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Designation>(
            DesignationSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<EmploymentType>(
            EmploymentTypeSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Grade>(
            GradeSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<HolidayGroup>(
            HolidayGroupSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Location>(
            LocationSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<ShiftGroup>(
            ShiftGroupSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<ShiftRoster>(
            ShiftRosterSeeds, cancellationToken);

        addedCount += await AddMissingNamesAsync<Team>(
            TeamSeeds, cancellationToken);

        if (addedCount == 0)
        {
            logger.LogInformation("Master seed data is already present.");
            return;
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {SeedCount} master-data records.",
            addedCount);
    }

    private async Task<int> AddMissingNamesAsync<TEntity>(
        IEnumerable<(string Name, bool IsActive)> seeds,
        CancellationToken cancellationToken)
        where TEntity : class, INamedActiveEntity, new()
    {
        var set = context.Set<TEntity>();

        var existingNames = await set
            .AsNoTracking()
            .Select(entity => entity.Name)
            .ToListAsync(cancellationToken);

        var knownNames = new HashSet<string>(
            existingNames,
            StringComparer.OrdinalIgnoreCase);

        var entitiesToAdd = new List<TEntity>();

        foreach (var (name, isActive) in seeds)
        {
            var normalizedName = name.Trim();

            // Also prevents duplicate names within the seed list itself.
            if (string.IsNullOrWhiteSpace(normalizedName) ||
                !knownNames.Add(normalizedName))
            {
                continue;
            }

            entitiesToAdd.Add(new TEntity
            {
                Name = normalizedName,
                IsActive = isActive
            });
        }

        if (entitiesToAdd.Count > 0)
        {
            await set.AddRangeAsync(entitiesToAdd, cancellationToken);
        }

        return entitiesToAdd.Count;
    }
}