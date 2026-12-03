using Microsoft.Extensions.Logging;

namespace CardAccessManagement.Infrastructure.Data.Seeding;

public class DatabaseSeedRunner(IEnumerable<IDataSeeder> seeders, ILogger<DatabaseSeedRunner> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        foreach (var seeder in seeders.OrderBy(s => s.Order))
        {
            await seeder.SeedAsync(ct);
        }
        logger.LogInformation("Seed complete");
    }
}