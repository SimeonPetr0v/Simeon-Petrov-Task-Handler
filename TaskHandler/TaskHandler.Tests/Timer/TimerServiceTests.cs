using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Data.Enums;
using TaskHandler.Services.Common;
using TaskHandler.Services.TimeEntries;
using TaskHandler.Services.TimeEntries.Models;
using TaskHandler.Services.Timer;
using TaskHandler.Services.Timer.Models;

namespace TaskHandler.Tests.Timer;

public class TimerServiceTests : IDisposable
{
    private const string EmployeeId = "employee-id";
    private const string ColleagueId = "colleague-id";

    private static readonly CurrentUser Employee = new(EmployeeId, IsAdministrator: false);
    private static readonly CurrentUser Colleague = new(ColleagueId, IsAdministrator: false);

    private readonly ApplicationDbContext context = TestDbContextFactory.Create();
    private readonly FakeClock clock = new(new DateTime(2026, 12, 17, 7, 0, 0, DateTimeKind.Utc));
    private readonly TimerService service;
    private readonly int billableTaskId;
    private readonly int internalTaskId;

    public TimerServiceTests()
    {
        service = new TimerService(context, clock);
        (billableTaskId, internalTaskId) = SeedAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task StartAsync_CreatesRunningTimerThatSurvivesReload()
    {
        var result = await service.StartAsync(Start(billableTaskId, "Дизайн на кошницата"), Employee);
        clock.UtcNow = clock.UtcNow.AddSeconds(95);

        var running = await service.GetRunningAsync(Employee);

        Assert.True(result.Succeeded);
        Assert.NotNull(running);
        Assert.Equal(95, running.ElapsedSeconds);
        Assert.Equal("Дизайн", running.TaskName);
        Assert.Equal(new DateTime(2026, 12, 17, 9, 0, 0), running.StartedOnLocal);
    }

    [Fact]
    public async Task StartAsync_SecondTimer_IsRejected()
    {
        await service.StartAsync(Start(billableTaskId), Employee);

        var result = await service.StartAsync(Start(internalTaskId), Employee);

        Assert.Equal(TimerService.AlreadyRunningError, result.Error);
        Assert.Single(context.RunningTimers);
    }

    [Fact]
    public async Task StartAsync_DifferentUsers_EachHaveOwnTimer()
    {
        await service.StartAsync(Start(billableTaskId), Employee);

        var result = await service.StartAsync(Start(billableTaskId), Colleague);

        Assert.True(result.Succeeded);
        Assert.Equal(2, context.RunningTimers.Count());
    }

    [Fact]
    public async Task StartAsync_TaskOfProjectWithoutMembership_Fails()
    {
        var foreignTask = new ProjectTask { Name = "Чужда", Project = new Project { Name = "Чужд", Client = new Client { Name = "Бета" } } };
        context.ProjectTasks.Add(foreignTask);
        await context.SaveChangesAsync();

        var result = await service.StartAsync(Start(foreignTask.Id), Employee);

        Assert.Equal(TimerService.TaskNotAvailableError, result.Error);
    }

    [Fact]
    public async Task StopAsync_CreatesTimerEntryWithRateAndRemovesTimer()
    {
        await service.StartAsync(Start(billableTaskId, "Кошница"), Employee);
        clock.UtcNow = clock.UtcNow.AddMinutes(150);

        var result = await service.StopAsync(Employee);

        Assert.True(result.Succeeded);
        Assert.Empty(context.RunningTimers);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Equal(TimeEntrySource.Timer, entry.Source);
        Assert.Equal(150, entry.DurationMinutes);
        Assert.Equal(40m, entry.HourlyRate);
        Assert.True(entry.IsBillable);
        Assert.Equal("Кошница", entry.Description);
        Assert.Equal(new DateOnly(2026, 12, 17), entry.WorkDate);
    }

    [Fact]
    public async Task StopAsync_RoundsToNearestMinute()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddMinutes(10).AddSeconds(31);

        await service.StopAsync(Employee);

        Assert.Equal(11, (await context.TimeEntries.SingleAsync()).DurationMinutes);
    }

    [Fact]
    public async Task StopAsync_UnderOneMinute_KeepsTimerRunning()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddSeconds(20);

        var result = await service.StopAsync(Employee);

        Assert.Equal(TimerService.TooShortError, result.Error);
        Assert.Single(context.RunningTimers);
        Assert.Empty(context.TimeEntries);
    }

    [Fact]
    public async Task StopAsync_OverTwentyFourHours_IsRejected()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddHours(25);

        var result = await service.StopAsync(Employee);

        Assert.Equal(TimerService.TooLongError, result.Error);
    }

    [Fact]
    public async Task StopAsync_OverlappingManualEntry_KeepsTimerRunning()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        var manual = new TimeEntryService(context, clock);
        await manual.CreateAsync(new TimeEntryFormModel
        {
            ProjectTaskId = internalTaskId,
            WorkDate = new DateOnly(2026, 12, 17),
            StartTime = new TimeOnly(9, 30),
            EndTime = new TimeOnly(10, 0),
        }, Employee);
        clock.UtcNow = clock.UtcNow.AddHours(2);

        var result = await service.StopAsync(Employee);

        Assert.Equal(TimerService.OverlapError, result.Error);
        Assert.Single(context.RunningTimers);
    }

    [Fact]
    public async Task StopAsync_PastMidnight_UsesStartDate()
    {
        clock.UtcNow = new DateTime(2026, 12, 17, 21, 0, 0, DateTimeKind.Utc);
        await service.StartAsync(Start(billableTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddHours(2);

        await service.StopAsync(Employee);

        var entry = await context.TimeEntries.SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 17), entry.WorkDate);
        Assert.Equal(120, entry.DurationMinutes);
    }

    [Fact]
    public async Task StopAsync_NonBillableProject_CreatesNonBillableEntry()
    {
        await service.StartAsync(Start(internalTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddMinutes(30);

        await service.StopAsync(Employee);

        Assert.False((await context.TimeEntries.SingleAsync()).IsBillable);
    }

    [Fact]
    public async Task StopAsync_TaskArchivedWhileRunning_StillCreatesEntry()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        var task = await context.ProjectTasks.FindAsync(billableTaskId);
        task!.IsArchived = true;
        await context.SaveChangesAsync();
        clock.UtcNow = clock.UtcNow.AddMinutes(45);

        var result = await service.StopAsync(Employee);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task StopAsync_WithoutTimer_Fails()
    {
        var result = await service.StopAsync(Employee);

        Assert.Equal(TimerService.NotRunningError, result.Error);
    }

    [Fact]
    public async Task DiscardAsync_RemovesTimerWithoutEntry()
    {
        await service.StartAsync(Start(billableTaskId), Employee);
        clock.UtcNow = clock.UtcNow.AddMinutes(30);

        var result = await service.DiscardAsync(Employee);

        Assert.True(result.Succeeded);
        Assert.Empty(context.RunningTimers);
        Assert.Empty(context.TimeEntries);
        Assert.Null(await service.GetRunningAsync(Employee));
    }

    private async Task<(int BillableTaskId, int InternalTaskId)> SeedAsync()
    {
        context.Users.AddRange(
            new ApplicationUser { Id = EmployeeId, Email = "employee@test" },
            new ApplicationUser { Id = ColleagueId, Email = "colleague@test" });

        var client = new Client { Name = "Алфа" };

        var billable = new Project { Name = "Сайт", Client = client, HourlyRate = 40m, IsBillable = true };
        billable.Members.Add(new ProjectMember { UserId = EmployeeId });
        billable.Members.Add(new ProjectMember { UserId = ColleagueId });
        var billableTask = new ProjectTask { Name = "Дизайн", Project = billable };

        var internalProject = new Project { Name = "Вътрешен", Client = client, IsBillable = false };
        internalProject.Members.Add(new ProjectMember { UserId = EmployeeId });
        var internalTask = new ProjectTask { Name = "Срещи", Project = internalProject };

        context.ProjectTasks.AddRange(billableTask, internalTask);
        await context.SaveChangesAsync();

        return (billableTask.Id, internalTask.Id);
    }

    private static TimerStartModel Start(int taskId, string? description = null)
    {
        return new TimerStartModel { ProjectTaskId = taskId, Description = description };
    }
}
