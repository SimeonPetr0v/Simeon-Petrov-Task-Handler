using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Services.Seeding.Contracts;

namespace TaskHandler.Web.Infrastructure;

public static class WebApplicationExtensions
{
    public static async Task PrepareDevelopmentDatabaseAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        using var scope = app.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<IUserSeeder>();
        await seeder.SeedAsync();
    }
}
