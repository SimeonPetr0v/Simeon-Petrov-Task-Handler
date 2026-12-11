using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Clients;
using TaskHandler.Services.Clients.Models;
using TaskHandler.Services.Common;

namespace TaskHandler.Tests.Clients;

public class ClientServiceTests : IDisposable
{
    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly ClientService service;

    public ClientServiceTests()
    {
        service = new ClientService(context);
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateAsync_ValidModel_SavesTrimmedClient()
    {
        var result = await service.CreateAsync(new ClientFormModel
        {
            Name = "  Алфа ООД  ",
            Email = "office@alfa.test",
            Phone = "   ",
        });

        Assert.True(result.Succeeded);

        var client = await context.Clients.FindAsync(result.Value);
        Assert.NotNull(client);
        Assert.Equal("Алфа ООД", client.Name);
        Assert.Equal("office@alfa.test", client.Email);
        Assert.Null(client.Phone);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameIgnoringCase_Fails()
    {
        await service.CreateAsync(new ClientFormModel { Name = "Алфа ООД" });

        var result = await service.CreateAsync(new ClientFormModel { Name = "алфа оод" });

        Assert.False(result.Succeeded);
        Assert.Equal(ClientService.DuplicateNameError, result.Error);
        Assert.Equal(1, context.Clients.Count());
    }

    [Fact]
    public async Task UpdateAsync_ExistingClient_ChangesData()
    {
        var created = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });

        var result = await service.UpdateAsync(created.Value, new ClientFormModel
        {
            Name = "Алфа ЕООД",
            Phone = "+359 888 123 456",
        });

        Assert.True(result.Succeeded);

        var model = await service.GetForEditAsync(created.Value);
        Assert.NotNull(model);
        Assert.Equal("Алфа ЕООД", model.Name);
        Assert.Equal("+359 888 123 456", model.Phone);
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnName_Succeeds()
    {
        var created = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });

        var result = await service.UpdateAsync(created.Value, new ClientFormModel { Name = "Алфа", Email = "a@alfa.test" });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_NameOfAnotherClient_Fails()
    {
        await service.CreateAsync(new ClientFormModel { Name = "Алфа" });
        var beta = await service.CreateAsync(new ClientFormModel { Name = "Бета" });

        var result = await service.UpdateAsync(beta.Value, new ClientFormModel { Name = "Алфа" });

        Assert.False(result.Succeeded);
        Assert.Equal(ClientService.DuplicateNameError, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_MissingClient_ReturnsNotFound()
    {
        var result = await service.UpdateAsync(999, new ClientFormModel { Name = "Някой" });

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
        Assert.Equal(ClientService.NotFoundError, result.Error);
    }

    [Fact]
    public async Task GetAllAsync_ArchivedClients_AreHiddenUnlessRequested()
    {
        var alfa = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });
        await service.CreateAsync(new ClientFormModel { Name = "Бета" });
        await service.SetArchivedAsync(alfa.Value, isArchived: true);

        var active = await service.GetAllAsync(includeArchived: false);
        var all = await service.GetAllAsync(includeArchived: true);

        Assert.Single(active);
        Assert.Equal("Бета", active[0].Name);
        Assert.Equal(2, all.Count);
        Assert.True(all.Single(client => client.Name == "Алфа").IsArchived);
    }

    [Fact]
    public async Task SetArchivedAsync_Restore_MakesClientActiveAgain()
    {
        var alfa = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });
        await service.SetArchivedAsync(alfa.Value, isArchived: true);

        await service.SetArchivedAsync(alfa.Value, isArchived: false);

        var active = await service.GetAllAsync(includeArchived: false);
        Assert.Single(active);
    }

    [Fact]
    public async Task DeleteAsync_ClientWithoutProjects_RemovesClient()
    {
        var alfa = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });

        var result = await service.DeleteAsync(alfa.Value);

        Assert.True(result.Succeeded);
        Assert.Empty(context.Clients);
    }

    [Fact]
    public async Task DeleteAsync_ClientWithProjects_FailsAndKeepsClient()
    {
        var alfa = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });
        context.Projects.Add(new Project { Name = "Онлайн магазин", ClientId = alfa.Value });
        await context.SaveChangesAsync();

        var result = await service.DeleteAsync(alfa.Value);

        Assert.False(result.Succeeded);
        Assert.Equal(ClientService.HasProjectsError, result.Error);
        Assert.Single(context.Clients);
    }

    [Fact]
    public async Task GetAllAsync_CountsProjectsPerClient()
    {
        var alfa = await service.CreateAsync(new ClientFormModel { Name = "Алфа" });
        context.Projects.AddRange(
            new Project { Name = "Сайт", ClientId = alfa.Value },
            new Project { Name = "Мобилно приложение", ClientId = alfa.Value });
        await context.SaveChangesAsync();

        var clients = await service.GetAllAsync(includeArchived: false);

        Assert.Equal(2, clients.Single().ProjectCount);
    }
}
