namespace CardAccessManagement.Infrastructure.Data.Seeding;

public interface IDataSeeder
{
    int Order { get; }

    Task SeedAsync(CancellationToken ct = default);
}