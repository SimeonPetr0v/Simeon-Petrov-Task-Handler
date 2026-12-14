using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Tasks.Contracts;
using TaskHandler.Services.Projects.Tasks.Models;

namespace TaskHandler.Services.Projects.Tasks;

public class ProjectTaskService(ApplicationDbContext context) : IProjectTaskService
{
    public const string ProjectNotFoundError = "Проектът не е намерен.";
    public const string TaskNotFoundError = "Задачата не е намерена.";
    public const string ForbiddenError = "Нямате права да управлявате задачите в този проект.";
    public const string ProjectArchivedError = "Проектът е архивиран. Възстановете го, за да добавяте задачи.";
    public const string DuplicateNameError = "В този проект вече има задача с това име.";
    public const string HasHistoryError = "По задачата има записано време или тя се използва в шаблон. Архивирайте я.";

    public async Task<ServiceResult<ProjectTasksPageModel>> GetAsync(
        int projectId,
        bool includeArchived,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckProjectAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return Convert<ProjectTasksPageModel>(access);
        }

        var project = await context.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId)
            .Select(project => new { project.Name, ClientName = project.Client.Name, project.IsArchived })
            .FirstAsync(cancellationToken);

        var query = context.ProjectTasks
            .AsNoTracking()
            .Where(task => task.ProjectId == projectId);

        if (!includeArchived)
        {
            query = query.Where(task => !task.IsArchived);
        }

        var tasks = await query
            .OrderBy(task => task.IsArchived)
            .ThenBy(task => task.Name)
            .Select(task => new ProjectTaskListItemModel(
                task.Id,
                task.Name,
                task.Description,
                task.IsArchived,
                task.TimeEntries.Count))
            .ToListAsync(cancellationToken);

        return ServiceResult<ProjectTasksPageModel>.Success(new ProjectTasksPageModel(
            projectId,
            project.Name,
            project.ClientName,
            project.IsArchived,
            includeArchived,
            tasks));
    }

    public async Task<ServiceResult<ProjectTaskFormModel>> GetForEditAsync(
        int projectId,
        int taskId,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindTaskAsync(projectId, taskId, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return Convert<ProjectTaskFormModel>(lookup);
        }

        var task = lookup.Value!;

        return ServiceResult<ProjectTaskFormModel>.Success(new ProjectTaskFormModel
        {
            Name = task.Name,
            Description = task.Description,
        });
    }

    public async Task<ServiceResult<int>> CreateAsync(
        int projectId,
        ProjectTaskFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckProjectAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return Convert<int>(access);
        }

        if (await context.Projects.AnyAsync(project => project.Id == projectId && project.IsArchived, cancellationToken))
        {
            return ServiceResult<int>.Failure(ProjectArchivedError);
        }

        var name = model.Name.Trim();

        if (await NameExistsAsync(projectId, name, excludeTaskId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure(DuplicateNameError);
        }

        var task = new ProjectTask
        {
            ProjectId = projectId,
            Name = name,
            Description = Normalize(model.Description),
        };

        context.ProjectTasks.Add(task);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(task.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int projectId,
        int taskId,
        ProjectTaskFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindTaskAsync(projectId, taskId, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup;
        }

        var name = model.Name.Trim();

        if (await NameExistsAsync(projectId, name, taskId, cancellationToken))
        {
            return ServiceResult.Failure(DuplicateNameError);
        }

        var task = lookup.Value!;
        task.Name = name;
        task.Description = Normalize(model.Description);

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetArchivedAsync(
        int projectId,
        int taskId,
        bool isArchived,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindTaskAsync(projectId, taskId, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup;
        }

        lookup.Value!.IsArchived = isArchived;
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(
        int projectId,
        int taskId,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindTaskAsync(projectId, taskId, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup;
        }

        var isUsed = await context.TimeEntries.AnyAsync(entry => entry.ProjectTaskId == taskId, cancellationToken)
            || await context.RunningTimers.AnyAsync(timer => timer.ProjectTaskId == taskId, cancellationToken)
            || await context.WeeklyTemplateEntries.AnyAsync(entry => entry.ProjectTaskId == taskId, cancellationToken);

        if (isUsed)
        {
            return ServiceResult.Failure(HasHistoryError);
        }

        context.ProjectTasks.Remove(lookup.Value!);
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> CheckProjectAccessAsync(int projectId, CurrentUser user, CancellationToken cancellationToken)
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

    private async Task<ServiceResult<ProjectTask>> FindTaskAsync(
        int projectId,
        int taskId,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var access = await CheckProjectAccessAsync(projectId, user, cancellationToken);

        if (!access.Succeeded)
        {
            return Convert<ProjectTask>(access);
        }

        var task = await context.ProjectTasks.FirstOrDefaultAsync(
            task => task.Id == taskId && task.ProjectId == projectId,
            cancellationToken);

        return task is null
            ? ServiceResult<ProjectTask>.NotFound(TaskNotFoundError)
            : ServiceResult<ProjectTask>.Success(task);
    }

    private Task<bool> NameExistsAsync(int projectId, string name, int? excludeTaskId, CancellationToken cancellationToken)
    {
        var normalized = name.ToUpper();

        return context.ProjectTasks.AnyAsync(
            task => task.ProjectId == projectId && task.Name.ToUpper() == normalized && task.Id != excludeTaskId,
            cancellationToken);
    }

    private static ServiceResult<T> Convert<T>(ServiceResult result)
    {
        return result.ErrorKind switch
        {
            ServiceErrorKind.NotFound => ServiceResult<T>.NotFound(result.Error!),
            ServiceErrorKind.Forbidden => ServiceResult<T>.Forbidden(result.Error!),
            _ => ServiceResult<T>.Failure(result.Error!),
        };
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
