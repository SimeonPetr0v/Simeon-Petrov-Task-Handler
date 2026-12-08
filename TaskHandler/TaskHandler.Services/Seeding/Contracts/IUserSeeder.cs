namespace TaskHandler.Services.Seeding.Contracts;

public interface IUserSeeder
{
    Task<int> SeedAsync(CancellationToken cancellationToken = default);
}
