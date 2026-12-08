using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskHandler.Data.Constants;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Seeding.Contracts;

namespace TaskHandler.Services.Seeding;

public class UserSeeder(
    UserManager<ApplicationUser> userManager,
    IOptions<SeedUsersOptions> options,
    ILogger<UserSeeder> logger) : IUserSeeder
{
    public async Task<int> SeedAsync(CancellationToken cancellationToken = default)
    {
        var created = 0;

        foreach (var seedUser in options.Value.Users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsValid(seedUser))
            {
                continue;
            }

            var user = await userManager.FindByEmailAsync(seedUser.Email);

            if (user is null)
            {
                user = await CreateUserAsync(seedUser);

                if (user is null)
                {
                    continue;
                }

                created++;
            }

            if (!await userManager.IsInRoleAsync(user, seedUser.Role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, seedUser.Role);
                LogErrors(roleResult, seedUser.Email);
            }
        }

        return created;
    }

    private async Task<ApplicationUser?> CreateUserAsync(SeedUserOptions seedUser)
    {
        var user = new ApplicationUser
        {
            UserName = seedUser.Email,
            Email = seedUser.Email,
            EmailConfirmed = true,
            FirstName = seedUser.FirstName,
            LastName = seedUser.LastName,
        };

        var result = await userManager.CreateAsync(user, seedUser.Password);

        if (!result.Succeeded)
        {
            LogErrors(result, seedUser.Email);
            return null;
        }

        logger.LogInformation("Seed user {Email} created with role {Role}.", seedUser.Email, seedUser.Role);
        return user;
    }

    private bool IsValid(SeedUserOptions seedUser)
    {
        if (string.IsNullOrWhiteSpace(seedUser.Email) || string.IsNullOrWhiteSpace(seedUser.Password))
        {
            logger.LogWarning("Seed user skipped: email and password are required.");
            return false;
        }

        if (!RoleNames.All.Contains(seedUser.Role))
        {
            logger.LogWarning("Seed user {Email} skipped: unknown role {Role}.", seedUser.Email, seedUser.Role);
            return false;
        }

        return true;
    }

    private void LogErrors(IdentityResult result, string email)
    {
        foreach (var error in result.Errors)
        {
            logger.LogWarning("Seed user {Email}: {Error}", email, error.Description);
        }
    }
}
