using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Data.Enums;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Tasks;
using TaskHandler.Services.Projects.Tasks.Models;

namespace TaskHandler.Tests.Projects;

public class ProjectTaskServiceTests : IDisposable
{
    private const string ManagerId = "manager-id";

    private static readonly CurrentUser Administrator = new("admin-id", IsAdministrator: true);
    private static readonly CurrentUser Manager = new(ManagerId, IsAdministrator: false);
    private static readonly CurrentUser OtherManager = new("other-manager-id", IsAdministrator: false);

    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly ProjectTaskService service;
    private readonly int projectId;
    private readonly int otherProjectId;

    public ProjectTaskServiceTests()
    {
        service = new ProjectTaskService(context);
        (projectId, otherProjectId) = SeedAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateAsync_ByProjectManager_SavesTrimmedTask()
    {
        var result = await service.CreateAsync(projectId, Form("  Дизайн  ", "  Начална страница  "), Manager);

        Assert.True(result.Succeeded);

        var task = await context.ProjectTasks.SingleAsync();
        Assert.Equal("Дизайн", task.Name);
        Assert.Equal("Начална страница", task.Description);
        Assert.Equal(projectId, task.ProjectId);
    }

    [Fact]
    public async Task CreateAsync_ByManagerOfAnotherProject_IsForbidden()
    {
        var result = await service.CreateAsync(projectId, Form("Дизайн"), OtherManager);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
        Assert.Empty(context.ProjectTasks);
    }

    [Fact]
    public async Task CreateAsync_MissingProject_ReturnsNotFound()
    {
        var result = await service.CreateAsync(999, Form("Дизайн"), Administrator);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task CreateAsync_ArchivedProject_Fails()
    {
        var project = await context.Projects.FindAsync(projectId);
        project!.IsArchived = true;
        await context.SaveChangesAsync();

        var result = await service.CreateAsync(projectId, Form("Дизайн"), Manager);

        Assert.Equal(ProjectTaskService.ProjectArchivedError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameInSameProject_Fails()
    {
        await service.CreateAsync(projectId, Form("Дизайн"), Manager);

        var result = await service.CreateAsync(projectId, Form("ДИЗАЙН"), Manager);

        Assert.Equal(ProjectTaskService.DuplicateNameError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_SameNameInAnotherProject_Succeeds()
    {
        await service.CreateAsync(projectId, Form("Дизайн"), Administrator);

        var result = await service.CreateAsync(otherProjectId, Form("Дизайн"), Administrator);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_TaskFromAnotherProject_ReturnsNotFound()
    {
        var created = await service.CreateAsync(otherProjectId, Form("Чужда"), Administrator);

        var result = await service.UpdateAsync(projectId, created.Value, Form("Опит"), Administrator);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task UpdateAsync_ChangesNameAndDescription()
    {
        var created = await service.CreateAsync(projectId, Form("Дизайн"), Manager);

        var result = await service.UpdateAsync(projectId, created.Value, Form("Дизайн v2", null), Manager);

        Assert.True(result.Succeeded);

        var model = (await service.GetForEditAsync(projectId, created.Value, Manager)).Value!;
        Assert.Equal("Дизайн v2", model.Name);
        Assert.Null(model.Description);
    }

    [Fact]
    public async Task GetAsync_HidesArchivedUnlessRequested()
    {
        var archived = await service.CreateAsync(projectId, Form("Стара"), Manager);
        await service.CreateAsync(projectId, Form("Нова"), Manager);
        await service.SetArchivedAsync(projectId, archived.Value, isArchived: true, Manager);

        var active = (await service.GetAsync(projectId, includeArchived: false, Manager)).Value!;
        var all = (await service.GetAsync(projectId, includeArchived: true, Manager)).Value!;

        Assert.Equal("Нова", Assert.Single(active.Tasks).Name);
        Assert.Equal(2, all.Tasks.Count);
    }

    [Fact]
    public async Task DeleteAsync_TaskWithoutHistory_RemovesTask()
    {
        var created = await service.CreateAsync(projectId, Form("Дизайн"), Manager);

        var result = await service.DeleteAsync(projectId, created.Value, Manager);

        Assert.True(result.Succeeded);
        Assert.Empty(context.ProjectTasks);
    }

    [Fact]
    public async Task DeleteAsync_TaskWithTimeEntries_FailsAndKeepsTask()
    {
        var created = await service.CreateAsync(projectId, Form("Дизайн"), Manager);
        context.TimeEntries.Add(new TimeEntry
        {
            UserId = ManagerId,
            ProjectTaskId = created.Value,
            WorkDate = new DateOnly(2026, 12, 14),
            DurationMinutes = 60,
            Source = TimeEntrySource.Manual,
        });
        await context.SaveChangesAsync();

        var result = await service.DeleteAsync(projectId, created.Value, Manager);

        Assert.Equal(ProjectTaskService.HasHistoryError, result.Error);
        Assert.Single(context.ProjectTasks);
    }

    [Fact]
    public async Task DeleteAsync_TaskWithRunningTimer_Fails()
    {
        var created = await service.CreateAsync(projectId, Form("Дизайн"), Manager);
        context.RunningTimers.Add(new RunningTimer
        {
            UserId = ManagerId,
            ProjectTaskId = created.Value,
            StartedOnUtc = DateTime.UtcNow,
        });
        await context.SaveChangesAsync();

        var result = await service.DeleteAsync(projectId, created.Value, Manager);

        Assert.Equal(ProjectTaskService.HasHistoryError, result.Error);
    }

    private async Task<(int ProjectId, int OtherProjectId)> SeedAsync()
    {
        var client = new Client { Name = "Алфа" };
        var project = new Project { Name = "Сайт", Client = client };
        project.Members.Add(new ProjectMember { UserId = ManagerId, IsProjectManager = true });
        var otherProject = new Project { Name = "Приложение", Client = client };

        context.Projects.AddRange(project, otherProject);
        await context.SaveChangesAsync();

        return (project.Id, otherProject.Id);
    }

    private static ProjectTaskFormModel Form(string name, string? description = null)
    {
        return new ProjectTaskFormModel { Name = name, Description = description };
    }
}
