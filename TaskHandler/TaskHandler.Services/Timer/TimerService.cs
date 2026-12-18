using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Data.Enums;
using TaskHandler.Services.Common;
using TaskHandler.Services.Common.Contracts;
using TaskHandler.Services.TimeEntries;
using TaskHandler.Services.Timer.Contracts;
using TaskHandler.Services.Timer.Models;

namespace TaskHandler.Services.Timer;

public class TimerService(ApplicationDbContext context, IAppClock clock) : ITimerService
{
    public const string AlreadyRunningError = "Вече имате работещ таймер. Спрете го, преди да пуснете нов.";
    public const string NotRunningError = "Нямате работещ таймер.";
    public const string TaskNotAvailableError = "Изберете активна задача от проект, в който участвате.";
    public const string TooShortError = "Таймерът работи по-малко от минута. Оставете го да работи или го откажете.";
    public const string TooLongError = "Таймерът работи повече от 24 часа. Откажете го и добавете времето ръчно.";
    public const string OverlapError = "Времето на таймера се застъпва с друг ваш запис. Поправете записа или откажете таймера.";

    public async Task<RunningTimerModel?> GetRunningAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        var timer = await context.RunningTimers
            .AsNoTracking()
            .Where(timer => timer.UserId == user.Id)
            .Select(timer => new
            {
                timer.ProjectTaskId,
                TaskName = timer.ProjectTask.Name,
                ProjectName = timer.ProjectTask.Project.Name,
                ClientName = timer.ProjectTask.Project.Client.Name,
                timer.StartedOnUtc,
                timer.Description,
                timer.IsBillable,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (timer is null)
        {
            return null;
        }

        var elapsed = (long)Math.Max(0, (clock.UtcNow - timer.StartedOnUtc).TotalSeconds);

        return new RunningTimerModel(
            timer.ProjectTaskId,
            timer.TaskName,
            timer.ProjectName,
            timer.ClientName,
            DateTime.SpecifyKind(timer.StartedOnUtc, DateTimeKind.Utc),
            clock.ToLocal(timer.StartedOnUtc),
            elapsed,
            timer.Description,
            timer.IsBillable);
    }

    public async Task<ServiceResult> StartAsync(TimerStartModel model, CurrentUser user, CancellationToken cancellationToken = default)
    {
        if (await context.RunningTimers.AnyAsync(timer => timer.UserId == user.Id, cancellationToken))
        {
            return ServiceResult.Failure(AlreadyRunningError);
        }

        var task = await TimeEntryRules.GetTaskForUserAsync(context, model.ProjectTaskId, user.Id, currentTaskId: null, cancellationToken);

        if (task is null)
        {
            return ServiceResult.Failure(TaskNotAvailableError);
        }

        var now = clock.UtcNow;

        context.RunningTimers.Add(new RunningTimer
        {
            UserId = user.Id,
            ProjectTaskId = model.ProjectTaskId,
            StartedOnUtc = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            IsBillable = model.IsBillable && task.ProjectIsBillable,
        });

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Failure(AlreadyRunningError);
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<int>> StopAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        var timer = await context.RunningTimers.FirstOrDefaultAsync(timer => timer.UserId == user.Id, cancellationToken);

        if (timer is null)
        {
            return ServiceResult<int>.Failure(NotRunningError);
        }

        var startUtc = DateTime.SpecifyKind(timer.StartedOnUtc, DateTimeKind.Utc);
        var endUtc = clock.UtcNow;
        var minutes = (int)Math.Round((endUtc - startUtc).TotalMinutes, MidpointRounding.AwayFromZero);

        if (minutes < 1)
        {
            return ServiceResult<int>.Failure(TooShortError);
        }

        if (!TimeEntryRules.IsValidDuration(minutes))
        {
            return ServiceResult<int>.Failure(TooLongError);
        }

        var task = await TimeEntryRules.GetTaskForUserAsync(context, timer.ProjectTaskId, user.Id, timer.ProjectTaskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult<int>.Failure(TaskNotAvailableError);
        }

        if (await TimeEntryRules.OverlapsAsync(context, user.Id, startUtc, endUtc, excludeEntryId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure(OverlapError);
        }

        var entry = new TimeEntry
        {
            UserId = user.Id,
            ProjectTaskId = timer.ProjectTaskId,
            WorkDate = DateOnly.FromDateTime(clock.ToLocal(startUtc)),
            StartUtc = startUtc,
            EndUtc = endUtc,
            DurationMinutes = minutes,
            Description = timer.Description,
            IsBillable = timer.IsBillable && task.ProjectIsBillable,
            HourlyRate = await TimeEntryRules.ResolveRateAsync(context, task, user.Id, cancellationToken),
            Source = TimeEntrySource.Timer,
        };

        context.TimeEntries.Add(entry);
        context.RunningTimers.Remove(timer);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(entry.Id);
    }

    public async Task<ServiceResult> DiscardAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        var timer = await context.RunningTimers.FirstOrDefaultAsync(timer => timer.UserId == user.Id, cancellationToken);

        if (timer is null)
        {
            return ServiceResult.Failure(NotRunningError);
        }

        context.RunningTimers.Remove(timer);
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }
}
