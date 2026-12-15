using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Data.Enums;
using TaskHandler.Services.Common;
using TaskHandler.Services.TimeEntries;
using TaskHandler.Services.TimeEntries.Models;

namespace TaskHandler.Tests.TimeEntries;

public class TimeEntryServiceTests : IDisposable
{
    private const string EmployeeId = "employee-id";
    private const string OtherId = "other-id";

    private static readonly CurrentUser Employee = new(EmployeeId, IsAdministrator: false);
    private static readonly CurrentUser Other = new(OtherId, IsAdministrator: false);
    private static readonly DateOnly Monday = new(2026, 12, 14);

    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly FakeClock clock = new(new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc));
    private readonly TimeEntryService service;
    private readonly SeedData seed;

    public TimeEntryServiceTests()
    {
        service = new TimeEntryService(context, clock);
        seed = SeedAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateAsync_WithStartAndEnd_StoresUtcAndDuration()
    {
        var result = await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 0, 11, 30), Employee);

        Assert.True(result.Succeeded);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Equal(new DateTime(2026, 12, 14, 7, 0, 0), entry.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 14, 9, 30, 0), entry.EndUtc);
        Assert.Equal(150, entry.DurationMinutes);
        Assert.Equal(TimeEntrySource.Manual, entry.Source);
    }

    [Fact]
    public async Task CreateAsync_WithDurationOnly_HasNoTimes()
    {
        var result = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 30), Employee);

        Assert.True(result.Succeeded);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Null(entry.StartUtc);
        Assert.Null(entry.EndUtc);
        Assert.Equal(90, entry.DurationMinutes);
    }

    [Fact]
    public async Task CreateAsync_CopiesRateByPriority()
    {
        await service.CreateAsync(Duration(seed.MemberRateTaskId, Monday, 1, 0), Employee);
        await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);
        await service.CreateAsync(Duration(seed.DefaultRateTaskId, Monday, 1, 0), Employee);

        var rates = await context.TimeEntries.OrderBy(entry => entry.Id).Select(entry => entry.HourlyRate).ToListAsync();

        Assert.Equal([55m, 40m, 25m], rates);
    }

    [Fact]
    public async Task CreateAsync_LaterRateChange_DoesNotChangeStoredRate()
    {
        await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 2, 0), Employee);

        var project = await context.Projects.SingleAsync(project => project.Name == "Сайт");
        project.HourlyRate = 100m;
        await context.SaveChangesAsync();

        var week = await service.GetWeekAsync(Employee, Monday);

        var entry = Assert.Single(week.Entries);
        Assert.Equal(40m, entry.HourlyRate);
        Assert.Equal(80m, entry.Amount);
    }

    [Fact]
    public async Task CreateAsync_TaskOfProjectWithoutMembership_Fails()
    {
        var result = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Other);

        Assert.Equal(TimeEntryService.TaskNotAvailableError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_ArchivedTask_Fails()
    {
        var task = await context.ProjectTasks.FindAsync(seed.ProjectRateTaskId);
        task!.IsArchived = true;
        await context.SaveChangesAsync();

        var result = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);

        Assert.Equal(TimeEntryService.TaskNotAvailableError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_OnlyStartTime_Fails()
    {
        var model = Duration(seed.ProjectRateTaskId, Monday, 1, 0);
        model.StartTime = new TimeOnly(9, 0);

        var result = await service.CreateAsync(model, Employee);

        Assert.Equal(TimeEntryService.StartEndPairError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_NoTimesAndNoDuration_Fails()
    {
        var model = new TimeEntryFormModel { ProjectTaskId = seed.ProjectRateTaskId, WorkDate = Monday };

        var result = await service.CreateAsync(model, Employee);

        Assert.Equal(TimeEntryService.DurationRequiredError, result.Error);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(24, 30)]
    public async Task CreateAsync_DurationOutOfRange_Fails(int hours, int minutes)
    {
        var result = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, hours, minutes), Employee);

        Assert.Equal(TimeEntryService.DurationRangeError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_PastMidnight_EndsNextDay()
    {
        var result = await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 22, 0, 2, 0), Employee);

        Assert.True(result.Succeeded);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Equal(240, entry.DurationMinutes);
        Assert.Equal(Monday, entry.WorkDate);
        Assert.Equal(new DateTime(2026, 12, 15, 0, 0, 0), entry.EndUtc);
    }

    [Fact]
    public async Task CreateAsync_OverlappingTimes_Fails()
    {
        await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 0, 11, 0), Employee);

        var result = await service.CreateAsync(Timed(seed.MemberRateTaskId, Monday, 10, 30, 12, 0), Employee);

        Assert.Equal(TimeEntryService.OverlapError, result.Error);
    }

    [Fact]
    public async Task CreateAsync_BackToBackTimes_AreAllowed()
    {
        await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 0, 11, 0), Employee);

        var result = await service.CreateAsync(Timed(seed.MemberRateTaskId, Monday, 11, 0, 12, 0), Employee);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_NonBillableProject_StoresNonBillable()
    {
        await service.CreateAsync(Duration(seed.DefaultRateTaskId, Monday, 1, 0), Employee);

        Assert.False((await context.TimeEntries.SingleAsync()).IsBillable);
    }

    [Fact]
    public async Task UpdateAsync_EntryOfAnotherUser_IsForbidden()
    {
        var created = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);

        var result = await service.UpdateAsync(created.Value, Duration(seed.ProjectRateTaskId, Monday, 2, 0), Other);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    [Fact]
    public async Task UpdateAsync_SameTask_KeepsStoredRate()
    {
        var created = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);
        var project = await context.Projects.SingleAsync(project => project.Name == "Сайт");
        project.HourlyRate = 100m;
        await context.SaveChangesAsync();

        await service.UpdateAsync(created.Value, Duration(seed.ProjectRateTaskId, Monday, 3, 0), Employee);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Equal(40m, entry.HourlyRate);
        Assert.Equal(180, entry.DurationMinutes);
    }

    [Fact]
    public async Task UpdateAsync_DifferentTask_RecalculatesRate()
    {
        var created = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);

        await service.UpdateAsync(created.Value, Duration(seed.MemberRateTaskId, Monday, 1, 0), Employee);

        Assert.Equal(55m, (await context.TimeEntries.SingleAsync()).HourlyRate);
    }

    [Fact]
    public async Task UpdateAsync_DoesNotOverlapWithItself()
    {
        var created = await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 0, 11, 0), Employee);

        var result = await service.UpdateAsync(created.Value, Timed(seed.ProjectRateTaskId, Monday, 9, 30, 11, 30), Employee);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task GetWeekAsync_ReturnsOnlyThisWeekWithTotalsAndLocalTimes()
    {
        await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 0, 10, 30), Employee);
        await service.CreateAsync(Duration(seed.DefaultRateTaskId, Monday.AddDays(2), 2, 0), Employee);
        await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday.AddDays(7), 5, 0), Employee);

        var week = await service.GetWeekAsync(Employee, Monday.AddDays(3));

        Assert.Equal(Monday, week.WeekStart);
        Assert.Equal(Monday.AddDays(6), week.WeekEnd);
        Assert.Equal(2, week.Entries.Count);
        Assert.Equal(210, week.TotalMinutes);
        Assert.Equal(90, week.BillableMinutes);
        Assert.Equal(60m, week.BillableAmount);
        Assert.Equal(new TimeOnly(9, 0), week.Entries[0].StartTime);
        Assert.Equal(new TimeOnly(10, 30), week.Entries[0].EndTime);
    }

    [Fact]
    public async Task GetTaskOptionsAsync_ReturnsOnlyActiveTasksOfOwnProjects()
    {
        var archived = await context.ProjectTasks.FindAsync(seed.MemberRateTaskId);
        archived!.IsArchived = true;
        await context.SaveChangesAsync();

        var options = await service.GetTaskOptionsAsync(Employee, includeTaskId: null);
        var forOther = await service.GetTaskOptionsAsync(Other, includeTaskId: null);

        Assert.Equal(2, options.Count);
        Assert.DoesNotContain(options, option => option.TaskId == seed.MemberRateTaskId);
        Assert.Empty(forOther);
    }

    [Fact]
    public async Task DeleteAsync_OwnEntry_RemovesIt()
    {
        var created = await service.CreateAsync(Duration(seed.ProjectRateTaskId, Monday, 1, 0), Employee);

        var result = await service.DeleteAsync(created.Value, Employee);

        Assert.True(result.Succeeded);
        Assert.Empty(context.TimeEntries);
    }

    [Fact]
    public async Task GetForEditAsync_TimedEntry_ReturnsLocalTimes()
    {
        var created = await service.CreateAsync(Timed(seed.ProjectRateTaskId, Monday, 9, 15, 17, 45), Employee);

        var model = (await service.GetForEditAsync(created.Value, Employee)).Value!;

        Assert.Equal(new TimeOnly(9, 15), model.StartTime);
        Assert.Equal(new TimeOnly(17, 45), model.EndTime);
        Assert.Null(model.Hours);
    }

    private async Task<SeedData> SeedAsync()
    {
        context.Users.AddRange(
            new ApplicationUser { Id = EmployeeId, Email = "employee@test", DefaultHourlyRate = 25m },
            new ApplicationUser { Id = OtherId, Email = "other@test" });

        var client = new Client { Name = "Алфа" };

        var projectWithRate = new Project { Name = "Сайт", Client = client, HourlyRate = 40m, IsBillable = true };
        projectWithRate.Members.Add(new ProjectMember { UserId = EmployeeId });
        var projectRateTask = new ProjectTask { Name = "Дизайн", Project = projectWithRate };

        var projectWithMemberRate = new Project { Name = "Приложение", Client = client, IsBillable = true };
        projectWithMemberRate.Members.Add(new ProjectMember { UserId = EmployeeId, HourlyRate = 55m });
        var memberRateTask = new ProjectTask { Name = "Програмиране", Project = projectWithMemberRate };

        var internalProject = new Project { Name = "Вътрешен", Client = client, IsBillable = false };
        internalProject.Members.Add(new ProjectMember { UserId = EmployeeId });
        var defaultRateTask = new ProjectTask { Name = "Срещи", Project = internalProject };

        context.ProjectTasks.AddRange(projectRateTask, memberRateTask, defaultRateTask);
        await context.SaveChangesAsync();

        return new SeedData(projectRateTask.Id, memberRateTask.Id, defaultRateTask.Id);
    }

    private static TimeEntryFormModel Timed(int taskId, DateOnly date, int startHour, int startMinute, int endHour, int endMinute)
    {
        return new TimeEntryFormModel
        {
            ProjectTaskId = taskId,
            WorkDate = date,
            StartTime = new TimeOnly(startHour, startMinute),
            EndTime = new TimeOnly(endHour, endMinute),
        };
    }

    private static TimeEntryFormModel Duration(int taskId, DateOnly date, int hours, int minutes)
    {
        return new TimeEntryFormModel
        {
            ProjectTaskId = taskId,
            WorkDate = date,
            Hours = hours,
            Minutes = minutes,
        };
    }

    private sealed record SeedData(int ProjectRateTaskId, int MemberRateTaskId, int DefaultRateTaskId);
}
