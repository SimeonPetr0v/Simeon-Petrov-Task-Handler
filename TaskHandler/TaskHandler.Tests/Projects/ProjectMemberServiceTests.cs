using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Constants;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Members;
using TaskHandler.Services.Projects.Members.Models;
using TaskHandler.Services.Rates;

namespace TaskHandler.Tests.Projects;

public class ProjectMemberServiceTests : IDisposable
{
    private const string ManagerId = "manager-id";
    private const string OtherManagerId = "other-manager-id";
    private const string EmployeeId = "employee-id";
    private const string InactiveId = "inactive-id";

    private static readonly CurrentUser Administrator = new("admin-id", IsAdministrator: true);
    private static readonly CurrentUser Manager = new(ManagerId, IsAdministrator: false);
    private static readonly CurrentUser OtherManager = new(OtherManagerId, IsAdministrator: false);

    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly ProjectMemberService service;
    private readonly int projectId;

    public ProjectMemberServiceTests()
    {
        service = new ProjectMemberService(context);
        projectId = SeedAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task AddAsync_Employee_IsAddedWithOwnRate()
    {
        var result = await service.AddAsync(projectId, Form(EmployeeId, 55m), Manager);

        Assert.True(result.Succeeded);

        var member = await context.ProjectMembers.SingleAsync(m => m.UserId == EmployeeId);
        Assert.Equal(55m, member.HourlyRate);
        Assert.False(member.IsProjectManager);
    }

    [Fact]
    public async Task AddAsync_SameUserTwice_Fails()
    {
        await service.AddAsync(projectId, Form(EmployeeId), Manager);

        var result = await service.AddAsync(projectId, Form(EmployeeId), Manager);

        Assert.Equal(ProjectMemberService.AlreadyMemberError, result.Error);
    }

    [Fact]
    public async Task AddAsync_InactiveUser_Fails()
    {
        var result = await service.AddAsync(projectId, Form(InactiveId), Manager);

        Assert.Equal(ProjectMemberService.UserNotAvailableError, result.Error);
    }

    [Fact]
    public async Task AddAsync_EmployeeAsProjectManager_Fails()
    {
        var result = await service.AddAsync(projectId, Form(EmployeeId, isProjectManager: true), Manager);

        Assert.Equal(ProjectMemberService.ManagerRoleRequiredError, result.Error);
    }

    [Fact]
    public async Task AddAsync_ManagerAsProjectManager_Succeeds()
    {
        var result = await service.AddAsync(projectId, Form(OtherManagerId, isProjectManager: true), Administrator);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AddAsync_ByManagerOfAnotherProject_IsForbidden()
    {
        var result = await service.AddAsync(projectId, Form(EmployeeId), OtherManager);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    [Fact]
    public async Task UpdateAsync_ChangesRate()
    {
        await service.AddAsync(projectId, Form(EmployeeId, 30m), Manager);

        var result = await service.UpdateAsync(projectId, EmployeeId, Form(null, 35.5m), Manager);

        Assert.True(result.Succeeded);
        Assert.Equal(35.5m, (await context.ProjectMembers.SingleAsync(m => m.UserId == EmployeeId)).HourlyRate);
    }

    [Fact]
    public async Task UpdateAsync_ManagerRemovingOwnManagement_Fails()
    {
        var result = await service.UpdateAsync(projectId, ManagerId, Form(null, isProjectManager: false), Manager);

        Assert.Equal(ProjectMemberService.CannotChangeSelfError, result.Error);
        Assert.True((await context.ProjectMembers.SingleAsync(m => m.UserId == ManagerId)).IsProjectManager);
    }

    [Fact]
    public async Task RemoveAsync_Self_FailsForManagerButWorksForAdministrator()
    {
        var bySelf = await service.RemoveAsync(projectId, ManagerId, Manager);
        var byAdministrator = await service.RemoveAsync(projectId, ManagerId, Administrator);

        Assert.Equal(ProjectMemberService.CannotChangeSelfError, bySelf.Error);
        Assert.True(byAdministrator.Succeeded);
        Assert.Empty(context.ProjectMembers);
    }

    [Fact]
    public async Task RemoveAsync_NotMember_Fails()
    {
        var result = await service.RemoveAsync(projectId, EmployeeId, Manager);

        Assert.Equal(ProjectMemberService.NotMemberError, result.Error);
    }

    [Fact]
    public async Task GetAsync_ShowsEffectiveRatesAndAvailableUsers()
    {
        await service.AddAsync(projectId, Form(EmployeeId), Manager);

        var result = await service.GetAsync(projectId, Manager);

        Assert.True(result.Succeeded);
        var page = result.Value!;

        var manager = page.Members.Single(m => m.UserId == ManagerId);
        Assert.Equal(60m, manager.EffectiveHourlyRate);
        Assert.Equal(HourlyRateSource.Member, manager.RateSource);

        var employee = page.Members.Single(m => m.UserId == EmployeeId);
        Assert.Equal(40m, employee.EffectiveHourlyRate);
        Assert.Equal(HourlyRateSource.Project, employee.RateSource);
        Assert.Equal("Иван Иванов", employee.DisplayName);

        var available = Assert.Single(page.AvailableUsers);
        Assert.Equal(OtherManagerId, available.Value);
    }

    [Fact]
    public async Task GetAsync_MissingProject_ReturnsNotFound()
    {
        var result = await service.GetAsync(999, Administrator);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    private async Task<int> SeedAsync()
    {
        context.Users.AddRange(
            new ApplicationUser { Id = ManagerId, Email = "manager@test", FirstName = "Мария", LastName = "Петрова" },
            new ApplicationUser { Id = OtherManagerId, Email = "other@test", FirstName = "Георги", LastName = "Георгиев" },
            new ApplicationUser { Id = EmployeeId, Email = "employee@test", FirstName = "Иван", LastName = "Иванов", DefaultHourlyRate = 25m },
            new ApplicationUser { Id = InactiveId, Email = "inactive@test", IsActive = false });

        var managerRoleId = (await context.Roles.SingleAsync(role => role.Name == RoleNames.Manager)).Id;
        var employeeRoleId = (await context.Roles.SingleAsync(role => role.Name == RoleNames.Employee)).Id;

        context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = ManagerId, RoleId = managerRoleId },
            new IdentityUserRole<string> { UserId = OtherManagerId, RoleId = managerRoleId },
            new IdentityUserRole<string> { UserId = EmployeeId, RoleId = employeeRoleId });

        var client = new Client { Name = "Алфа" };
        var project = new Project { Name = "Сайт", Client = client, HourlyRate = 40m };
        project.Members.Add(new ProjectMember { UserId = ManagerId, IsProjectManager = true, HourlyRate = 60m });

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        return project.Id;
    }

    private static ProjectMemberFormModel Form(string? userId, decimal? hourlyRate = null, bool isProjectManager = false)
    {
        return new ProjectMemberFormModel
        {
            UserId = userId,
            HourlyRate = hourlyRate,
            IsProjectManager = isProjectManager,
        };
    }
}
