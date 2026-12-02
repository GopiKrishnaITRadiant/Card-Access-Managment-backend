namespace CardAccessManagement.Infrastructure.Data.Seeding;

public interface IMasterSeed
{
    int Order { get; }

    Task SeedAsync(CancellationToken ct = default);
}