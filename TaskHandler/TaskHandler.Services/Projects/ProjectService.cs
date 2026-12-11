using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Contracts;
using TaskHandler.Services.Projects.Models;

namespace TaskHandler.Services.Projects;

public class ProjectService(ApplicationDbContext context) : IProjectService
{
    public const string NotFoundError = "Проектът не е намерен.";
    public const string ForbiddenError = "Нямате права да управлявате този проект.";
    public const string ClientNotAvailableError = "Избраният клиент не съществува или е архивиран.";
    public const string DuplicateNameError = "Този клиент вече има проект с това име.";
    public const string HasTasksError = "Проектът има задачи и не може да бъде изтрит. Архивирайте го.";

    public async Task<IReadOnlyList<ProjectListItemModel>> GetAllAsync(
        CurrentUser user,
        bool includeArchived,
        int? clientId,
        CancellationToken cancellationToken = default)
    {
        var query = VisibleProjects(user).AsNoTracking();

        if (!includeArchived)
        {
            query = query.Where(project => !project.IsArchived);
        }

        if (clientId is not null)
        {
            query = query.Where(project => project.ClientId == clientId);
        }

        return await query
            .OrderBy(project => project.IsArchived)
            .ThenBy(project => project.Client.Name)
            .ThenBy(project => project.Name)
            .Select(project => new ProjectListItemModel(
                project.Id,
                project.Name,
                project.ClientId,
                project.Client.Name,
                project.HourlyRate,
                project.IsBillable,
                project.IsArchived,
                project.Tasks.Count,
                project.Members.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<ProjectFormModel>> GetForEditAsync(
        int id,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(id, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access.ErrorKind == ServiceErrorKind.NotFound
                ? ServiceResult<ProjectFormModel>.NotFound(access.Error!)
                : ServiceResult<ProjectFormModel>.Forbidden(access.Error!);
        }

        var model = await context.Projects
            .AsNoTracking()
            .Where(project => project.Id == id)
            .Select(project => new ProjectFormModel
            {
                ClientId = project.ClientId,
                Name = project.Name,
                Description = project.Description,
                HourlyRate = project.HourlyRate,
                IsBillable = project.IsBillable,
            })
            .FirstAsync(cancellationToken);

        return ServiceResult<ProjectFormModel>.Success(model);
    }

    public async Task<IReadOnlyList<SelectOptionModel>> GetClientOptionsAsync(
        int? selectedClientId,
        CancellationToken cancellationToken = default)
    {
        return await context.Clients
            .AsNoTracking()
            .Where(client => !client.IsArchived || client.Id == selectedClientId)
            .OrderBy(client => client.Name)
            .Select(client => new SelectOptionModel(client.Id.ToString(), client.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        ProjectFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(model, projectId: null, currentClientId: null, cancellationToken);

        if (!validation.Succeeded)
        {
            return ServiceResult<int>.Failure(validation.Error!);
        }

        var project = new Project
        {
            ClientId = model.ClientId,
            Name = model.Name.Trim(),
            Description = Normalize(model.Description),
            HourlyRate = model.HourlyRate,
            IsBillable = model.IsBillable,
        };

        if (!user.IsAdministrator)
        {
            project.Members.Add(new ProjectMember
            {
                UserId = user.Id,
                IsProjectManager = true,
            });
        }

        context.Projects.Add(project);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(project.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        ProjectFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(id, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access;
        }

        var project = await context.Projects.FirstAsync(project => project.Id == id, cancellationToken);

        var validation = await ValidateAsync(model, id, project.ClientId, cancellationToken);

        if (!validation.Succeeded)
        {
            return validation;
        }

        project.ClientId = model.ClientId;
        project.Name = model.Name.Trim();
        project.Description = Normalize(model.Description);
        project.HourlyRate = model.HourlyRate;
        project.IsBillable = model.IsBillable;

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetArchivedAsync(
        int id,
        bool isArchived,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(id, user, cancellationToken);

        if (!access.Succeeded)
        {
            return access;
        }

        var project = await context.Projects.FirstAsync(project => project.Id == id, cancellationToken);
        project.IsArchived = isArchived;

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var project = await context.Projects
            .Include(project => project.Members)
            .FirstOrDefaultAsync(project => project.Id == id, cancellationToken);

        if (project is null)
        {
            return ServiceResult.NotFound(NotFoundError);
        }

        if (!user.IsAdministrator)
        {
            return ServiceResult.Forbidden(ForbiddenError);
        }

        if (await context.ProjectTasks.AnyAsync(task => task.ProjectId == id, cancellationToken))
        {
            return ServiceResult.Failure(HasTasksError);
        }

        context.ProjectMembers.RemoveRange(project.Members);
        context.Projects.Remove(project);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private IQueryable<Project> VisibleProjects(CurrentUser user)
    {
        if (user.IsAdministrator)
        {
            return context.Projects;
        }

        return context.Projects.Where(project => project.Members.Any(
            member => member.UserId == user.Id && member.IsProjectManager));
    }

    private async Task<ServiceResult> CheckAccessAsync(int id, CurrentUser user, CancellationToken cancellationToken)
    {
        if (!await context.Projects.AnyAsync(project => project.Id == id, cancellationToken))
        {
            return ServiceResult.NotFound(NotFoundError);
        }

        if (!await VisibleProjects(user).AnyAsync(project => project.Id == id, cancellationToken))
        {
            return ServiceResult.Forbidden(ForbiddenError);
        }

        return ServiceResult.Success();
    }

    private async Task<ServiceResult> ValidateAsync(
        ProjectFormModel model,
        int? projectId,
        int? currentClientId,
        CancellationToken cancellationToken)
    {
        var clientIsAvailable = await context.Clients.AnyAsync(
            client => client.Id == model.ClientId && (!client.IsArchived || client.Id == currentClientId),
            cancellationToken);

        if (!clientIsAvailable)
        {
            return ServiceResult.Failure(ClientNotAvailableError);
        }

        var normalizedName = model.Name.Trim().ToUpper();

        var nameTaken = await context.Projects.AnyAsync(
            project => project.ClientId == model.ClientId
                && project.Name.ToUpper() == normalizedName
                && project.Id != projectId,
            cancellationToken);

        return nameTaken ? ServiceResult.Failure(DuplicateNameError) : ServiceResult.Success();
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
