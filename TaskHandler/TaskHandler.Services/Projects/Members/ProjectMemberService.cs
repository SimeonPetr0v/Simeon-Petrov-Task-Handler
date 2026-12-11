using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Constants;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Members.Contracts;
using TaskHandler.Services.Projects.Members.Models;
using TaskHandler.Services.Rates;

namespace TaskHandler.Services.Projects.Members;

public class ProjectMemberService(ApplicationDbContext context) : IProjectMemberService
{
    public const string ProjectNotFoundError = "Проектът не е намерен.";
    public const string ForbiddenError = "Нямате права да управлявате участниците в този проект.";
    public const string UserNotAvailableError = "Изберете активен потребител.";
    public const string AlreadyMemberError = "Потребителят вече участва в проекта.";
    public const string NotMemberError = "Потребителят не участва в проекта.";
    public const string ManagerRoleRequiredError = "Мениджър на проект може да бъде само потребител с роля „Мениджър“.";
    public const string CannotChangeSelfError = "Не можете да премахнете собствените си права на мениджър на проекта.";

    public async Task<ServiceResult<ProjectMembersPageModel>> GetAsync(
        int projectId,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access.ErrorKind == ServiceErrorKind.NotFound
                ? ServiceResult<ProjectMembersPageModel>.NotFound(access.Error!)
                : ServiceResult<ProjectMembersPageModel>.Forbidden(access.Error!);
        }

        var project = await context.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId)
            .Select(project => new { project.Id, project.Name, ClientName = project.Client.Name, project.HourlyRate })
            .FirstAsync(cancellationToken);

        var memberRows = await context.ProjectMembers
            .AsNoTracking()
            .Where(member => member.ProjectId == projectId)
            .Select(member => new
            {
                member.UserId,
                member.User.FirstName,
                member.User.LastName,
                member.User.Email,
                member.HourlyRate,
                member.IsProjectManager,
                member.User.DefaultHourlyRate,
            })
            .ToListAsync(cancellationToken);

        var members = memberRows
            .Select(row => new ProjectMemberModel(
                row.UserId,
                DisplayName(row.FirstName, row.LastName, row.Email),
                row.Email,
                row.HourlyRate,
                row.IsProjectManager,
                row.DefaultHourlyRate,
                HourlyRateResolver.Resolve(row.HourlyRate, project.HourlyRate, row.DefaultHourlyRate),
                HourlyRateResolver.GetSource(row.HourlyRate, project.HourlyRate, row.DefaultHourlyRate)))
            .OrderByDescending(member => member.IsProjectManager)
            .ThenBy(member => member.DisplayName)
            .ToList();

        var memberIds = memberRows.Select(row => row.UserId).ToList();

        var availableRows = await context.Users
            .AsNoTracking()
            .Where(candidate => candidate.IsActive && !memberIds.Contains(candidate.Id))
            .Select(candidate => new { candidate.Id, candidate.FirstName, candidate.LastName, candidate.Email })
            .ToListAsync(cancellationToken);

        var availableUsers = availableRows
            .Select(row => new SelectOptionModel(row.Id, DisplayName(row.FirstName, row.LastName, row.Email)))
            .OrderBy(option => option.Text)
            .ToList();

        return ServiceResult<ProjectMembersPageModel>.Success(new ProjectMembersPageModel(
            project.Id,
            project.Name,
            project.ClientName,
            project.HourlyRate,
            members,
            availableUsers));
    }

    public async Task<ServiceResult> AddAsync(
        int projectId,
        ProjectMemberFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access;
        }

        if (string.IsNullOrWhiteSpace(model.UserId)
            || !await context.Users.AnyAsync(candidate => candidate.Id == model.UserId && candidate.IsActive, cancellationToken))
        {
            return ServiceResult.Failure(UserNotAvailableError);
        }

        if (await context.ProjectMembers.AnyAsync(
            member => member.ProjectId == projectId && member.UserId == model.UserId,
            cancellationToken))
        {
            return ServiceResult.Failure(AlreadyMemberError);
        }

        if (model.IsProjectManager && !await IsManagerAsync(model.UserId, cancellationToken))
        {
            return ServiceResult.Failure(ManagerRoleRequiredError);
        }

        context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = projectId,
            UserId = model.UserId,
            HourlyRate = model.HourlyRate,
            IsProjectManager = model.IsProjectManager,
        });

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(
        int projectId,
        string memberUserId,
        ProjectMemberFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access;
        }

        var member = await context.ProjectMembers.FirstOrDefaultAsync(
            member => member.ProjectId == projectId && member.UserId == memberUserId,
            cancellationToken);

        if (member is null)
        {
            return ServiceResult.Failure(NotMemberError);
        }

        if (!user.IsAdministrator && memberUserId == user.Id && !model.IsProjectManager)
        {
            return ServiceResult.Failure(CannotChangeSelfError);
        }

        if (model.IsProjectManager && !member.IsProjectManager && !await IsManagerAsync(memberUserId, cancellationToken))
        {
            return ServiceResult.Failure(ManagerRoleRequiredError);
        }

        member.HourlyRate = model.HourlyRate;
        member.IsProjectManager = model.IsProjectManager;

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAsync(
        int projectId,
        string memberUserId,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access;
        }

        var member = await context.ProjectMembers.FirstOrDefaultAsync(
            member => member.ProjectId == projectId && member.UserId == memberUserId,
            cancellationToken);

        if (member is null)
        {
            return ServiceResult.Failure(NotMemberError);
        }

        if (!user.IsAdministrator && memberUserId == user.Id)
        {
            return ServiceResult.Failure(CannotChangeSelfError);
        }

        context.ProjectMembers.Remove(member);
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> CheckAccessAsync(int projectId, CurrentUser user, CancellationToken cancellationToken)
    {
        if (!await context.Projects.AnyAsync(project => project.Id == projectId, cancellationToken))
        {
            return ServiceResult.NotFound(ProjectNotFoundError);
        }

        if (!await context.Projects.ManagedBy(user).AnyAsync(project => project.Id == projectId, cancellationToken))
        {
            return ServiceResult.Forbidden(ForbiddenError);
        }

        return ServiceResult.Success();
    }

    private Task<bool> IsManagerAsync(string userId, CancellationToken cancellationToken)
    {
        return context.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId
                && context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == RoleNames.Manager),
            cancellationToken);
    }

    private static string DisplayName(string firstName, string lastName, string? email)
    {
        var fullName = $"{firstName} {lastName}".Trim();
        return fullName.Length > 0 ? fullName : email ?? string.Empty;
    }
}
