using System.Security.Claims;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Common;

namespace TaskHandler.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in.");

        return new CurrentUser(id, principal.IsInRole(RoleNames.Administrator));
    }
}
