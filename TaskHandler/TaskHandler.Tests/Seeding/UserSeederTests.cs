using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskHandler.Data;
using TaskHandler.Data.Constants;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Seeding;
using TaskHandler.Services.Seeding.Contracts;

namespace TaskHandler.Tests.Seeding;

public class UserSeederTests
{
    private const string ValidPassword = "Test!Pass123";

    [Fact]
    public async Task SeedAsync_CreatesConfiguredUserWithRoleAndConfirmedEmail()
    {
        using var provider = BuildProvider(
            new SeedUserOptions
            {
                Email = "admin@taskhandler.test",
                Password = ValidPassword,
                FirstName = "Админ",
                LastName = "Тестов",
                Role = RoleNames.Administrator,
            });

        var created = await SeedAsync(provider);

        Assert.Equal(1, created);

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("admin@taskhandler.test");

        Assert.NotNull(user);
        Assert.True(user.EmailConfirmed);
        Assert.Equal("Админ", user.FirstName);
        Assert.Equal("Тестов", user.LastName);
        Assert.True(await userManager.IsInRoleAsync(user, RoleNames.Administrator));
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotCreateDuplicates()
    {
        using var provider = BuildProvider(
            new SeedUserOptions
            {
                Email = "manager@taskhandler.test",
                Password = ValidPassword,
                Role = RoleNames.Manager,
            });

        var firstRun = await SeedAsync(provider);
        var secondRun = await SeedAsync(provider);

        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun);

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await context.Users.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_UnknownRole_SkipsUser()
    {
        using var provider = BuildProvider(
            new SeedUserOptions
            {
                Email = "ghost@taskhandler.test",
                Password = ValidPassword,
                Role = "SuperUser",
            });

        var created = await SeedAsync(provider);

        Assert.Equal(0, created);
    }

    [Fact]
    public async Task SeedAsync_MissingPassword_SkipsUser()
    {
        using var provider = BuildProvider(
            new SeedUserOptions
            {
                Email = "nopassword@taskhandler.test",
                Role = RoleNames.Employee,
            });

        var created = await SeedAsync(provider);

        Assert.Equal(0, created);
    }

    [Fact]
    public async Task SeedAsync_PasswordRejectedByPolicy_SkipsUser()
    {
        using var provider = BuildProvider(
            new SeedUserOptions
            {
                Email = "weak@taskhandler.test",
                Password = "123",
                Role = RoleNames.Employee,
            });

        var created = await SeedAsync(provider);

        Assert.Equal(0, created);
    }

    private static async Task<int> SeedAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IUserSeeder>();
        return await seeder.SeedAsync();
    }

    private static ServiceProvider BuildProvider(params SeedUserOptions[] users)
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.Configure<SeedUsersOptions>(options => options.Users = [.. users]);
        services.AddScoped<IUserSeeder, UserSeeder>();

        var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();

        return provider;
    }
}
