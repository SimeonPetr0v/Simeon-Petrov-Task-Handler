using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects;
using TaskHandler.Services.Projects.Models;

namespace TaskHandler.Tests.Projects;

public class ProjectServiceTests : IDisposable
{
    private static readonly CurrentUser Administrator = new("admin-id", IsAdministrator: true);
    private static readonly CurrentUser Manager = new("manager-id", IsAdministrator: false);
    private static readonly CurrentUser OtherManager = new("other-manager-id", IsAdministrator: false);

    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly ProjectService service;

    public ProjectServiceTests()
    {
        service = new ProjectService(context);
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateAsync_ByManager_AddsManagerAsProjectManagerMember()
    {
        var clientId = await AddClientAsync("Алфа");

        var result = await service.CreateAsync(Form(clientId, "  Онлайн магазин  ", 40.50m), Manager);

        Assert.True(result.Succeeded);

        var project = await context.Projects.Include(p => p.Members).SingleAsync();
        Assert.Equal("Онлайн магазин", project.Name);
        Assert.Equal(40.50m, project.HourlyRate);

        var member = Assert.Single(project.Members);
        Assert.Equal(Manager.Id, member.UserId);
        Assert.True(member.IsProjectManager);
    }

    [Fact]
    public async Task CreateAsync_ByAdministrator_DoesNotAddMembers()
    {
        var clientId = await AddClientAsync("Алфа");

        await service.CreateAsync(Form(clientId, "Сайт"), Administrator);

        Assert.Empty(context.ProjectMembers);
    }

    [Fact]
    public async Task CreateAsync_ArchivedClient_Fails()
    {
        var clientId = await AddClientAsync("Алфа", isArchived: true);

        var result = await service.CreateAsync(Form(clientId, "Сайт"), Administrator);

        Assert.False(result.Succeeded);
        Assert.Equal(ProjectService.ClientNotAvailableError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_MissingClient_Fails()
    {
        var result = await service.CreateAsync(Form(999, "Сайт"), Administrator);

        Assert.False(result.Succeeded);
        Assert.Equal(ProjectService.ClientNotAvailableError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_SameNameForSameClient_Fails()
    {
        var clientId = await AddClientAsync("Алфа");
        await service.CreateAsync(Form(clientId, "Сайт"), Administrator);

        var result = await service.CreateAsync(Form(clientId, "САЙТ"), Administrator);

        Assert.False(result.Succeeded);
        Assert.Equal(ProjectService.DuplicateNameError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_SameNameForDifferentClient_Succeeds()
    {
        var alfa = await AddClientAsync("Алфа");
        var beta = await AddClientAsync("Бета");
        await service.CreateAsync(Form(alfa, "Сайт"), Administrator);

        var result = await service.CreateAsync(Form(beta, "Сайт"), Administrator);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task GetAllAsync_Manager_SeesOnlyOwnProjects()
    {
        var clientId = await AddClientAsync("Алфа");
        await service.CreateAsync(Form(clientId, "Моят проект"), Manager);
        await service.CreateAsync(Form(clientId, "Чужд проект"), OtherManager);
        await service.CreateAsync(Form(clientId, "Проект на админа"), Administrator);

        var managerProjects = await service.GetAllAsync(Manager, includeArchived: false, clientId: null);
        var adminProjects = await service.GetAllAsync(Administrator, includeArchived: false, clientId: null);

        Assert.Equal("Моят проект", Assert.Single(managerProjects).Name);
        Assert.Equal(3, adminProjects.Count);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByClientAndArchived()
    {
        var alfa = await AddClientAsync("Алфа");
        var beta = await AddClientAsync("Бета");
        var archived = await service.CreateAsync(Form(alfa, "Стар"), Administrator);
        await service.CreateAsync(Form(alfa, "Нов"), Administrator);
        await service.CreateAsync(Form(beta, "Друг"), Administrator);
        await service.SetArchivedAsync(archived.Value, isArchived: true, Administrator);

        var activeForAlfa = await service.GetAllAsync(Administrator, includeArchived: false, clientId: alfa);
        var allForAlfa = await service.GetAllAsync(Administrator, includeArchived: true, clientId: alfa);

        Assert.Equal("Нов", Assert.Single(activeForAlfa).Name);
        Assert.Equal(2, allForAlfa.Count);
    }

    [Fact]
    public async Task UpdateAsync_ForeignProjectByManager_IsForbidden()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Чужд проект"), OtherManager);

        var result = await service.UpdateAsync(created.Value, Form(clientId, "Опит"), Manager);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
        Assert.Equal("Чужд проект", (await context.Projects.SingleAsync()).Name);
    }

    [Fact]
    public async Task UpdateAsync_OwnProjectByManager_ChangesData()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Сайт", 30m), Manager);

        var result = await service.UpdateAsync(created.Value, Form(clientId, "Сайт v2", 45.75m, isBillable: false), Manager);

        Assert.True(result.Succeeded);

        var project = await context.Projects.SingleAsync();
        Assert.Equal("Сайт v2", project.Name);
        Assert.Equal(45.75m, project.HourlyRate);
        Assert.False(project.IsBillable);
    }

    [Fact]
    public async Task UpdateAsync_KeepsArchivedClient_WhenClientIsUnchanged()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Сайт"), Administrator);
        var client = await context.Clients.SingleAsync();
        client.IsArchived = true;
        await context.SaveChangesAsync();

        var result = await service.UpdateAsync(created.Value, Form(clientId, "Сайт (архив)"), Administrator);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task GetForEditAsync_MissingProject_ReturnsNotFound()
    {
        var result = await service.GetForEditAsync(999, Administrator);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task DeleteAsync_ByManager_IsForbidden()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Сайт"), Manager);

        var result = await service.DeleteAsync(created.Value, Manager);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
        Assert.Single(context.Projects);
    }

    [Fact]
    public async Task DeleteAsync_ProjectWithTasks_Fails()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Сайт"), Administrator);
        context.ProjectTasks.Add(new ProjectTask { Name = "Дизайн", ProjectId = created.Value });
        await context.SaveChangesAsync();

        var result = await service.DeleteAsync(created.Value, Administrator);

        Assert.False(result.Succeeded);
        Assert.Equal(ProjectService.HasTasksError, result.Error);
    }

    [Fact]
    public async Task DeleteAsync_ProjectWithMembersOnly_RemovesProjectAndMembers()
    {
        var clientId = await AddClientAsync("Алфа");
        var created = await service.CreateAsync(Form(clientId, "Сайт"), Manager);

        var result = await service.DeleteAsync(created.Value, Administrator);

        Assert.True(result.Succeeded);
        Assert.Empty(context.Projects);
        Assert.Empty(context.ProjectMembers);
    }

    [Fact]
    public async Task GetClientOptionsAsync_HidesArchivedClientsExceptSelected()
    {
        await AddClientAsync("Активен");
        var archived = await AddClientAsync("Архивиран", isArchived: true);

        var forCreate = await service.GetClientOptionsAsync(selectedClientId: null);
        var forEdit = await service.GetClientOptionsAsync(selectedClientId: archived);

        Assert.Equal("Активен", Assert.Single(forCreate).Text);
        Assert.Equal(2, forEdit.Count);
    }

    private async Task<int> AddClientAsync(string name, bool isArchived = false)
    {
        var client = new Client { Name = name, IsArchived = isArchived };
        context.Clients.Add(client);
        await context.SaveChangesAsync();
        return client.Id;
    }

    private static ProjectFormModel Form(int clientId, string name, decimal? hourlyRate = null, bool isBillable = true)
    {
        return new ProjectFormModel
        {
            ClientId = clientId,
            Name = name,
            HourlyRate = hourlyRate,
            IsBillable = isBillable,
        };
    }
}
