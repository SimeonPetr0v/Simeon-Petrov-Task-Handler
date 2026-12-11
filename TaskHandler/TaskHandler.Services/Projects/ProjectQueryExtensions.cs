using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;

namespace TaskHandler.Services.Projects;

public static class ProjectQueryExtensions
{
    public static IQueryable<Project> ManagedBy(this IQueryable<Project> projects, CurrentUser user)
    {
        if (user.IsAdministrator)
        {
            return projects;
        }

        return projects.Where(project => project.Members.Any(
            member => member.UserId == user.Id && member.IsProjectManager));
    }
}
