using TaskHandler.Services.Seeding.Contracts;

namespace TaskHandler.Web.Infrastructure;

public static class WebApplicationExtensions
{
    public static async Task SeedDevelopmentUsersAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IUserSeeder>();
        await seeder.SeedAsync();
    }
}
