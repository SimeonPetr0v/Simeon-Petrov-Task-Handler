using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Constants;
using TaskHandler.Data.Entities;
using TaskHandler.Data.Enums;
using TaskHandler.Services.Common;
using TaskHandler.Services.Common.Contracts;
using TaskHandler.Services.Rates;
using TaskHandler.Services.TimeEntries.Contracts;
using TaskHandler.Services.TimeEntries.Models;

namespace TaskHandler.Services.TimeEntries;

public class TimeEntryService(ApplicationDbContext context, IAppClock clock) : ITimeEntryService
{
    public const string NotFoundError = "Записът не е намерен.";
    public const string ForbiddenError = "Можете да променяте само собствените си записи.";
    public const string TaskNotAvailableError = "Изберете активна задача от проект, в който участвате.";
    public const string StartEndPairError = "Попълнете и начало, и край – или само продължителност.";
    public const string DurationRequiredError = "Въведете начало и край или продължителност.";
    public const string DurationRangeError = "Продължителността трябва да е между 1 минута и 24 часа.";
    public const string OverlapError = "Записът се застъпва с друг ваш запис в този период.";

    public async Task<TimeEntryWeekModel> GetWeekAsync(
        CurrentUser user,
        DateOnly anyDayOfWeek,
        CancellationToken cancellationToken = default)
    {
        var weekStart = AppClockExtensions.StartOfWeek(anyDayOfWeek);
        var weekEnd = weekStart.AddDays(6);

        var rows = await context.TimeEntries
            .AsNoTracking()
            .Where(entry => entry.UserId == user.Id && entry.WorkDate >= weekStart && entry.WorkDate <= weekEnd)
            .Select(entry => new
            {
                entry.Id,
                entry.WorkDate,
                entry.StartUtc,
                entry.EndUtc,
                entry.DurationMinutes,
                ClientName = entry.ProjectTask.Project.Client.Name,
                ProjectName = entry.ProjectTask.Project.Name,
                TaskName = entry.ProjectTask.Name,
                entry.Description,
                entry.IsBillable,
                entry.HourlyRate,
                entry.Source,
            })
            .ToListAsync(cancellationToken);

        var entries = rows
            .Select(row => new TimeEntryListItemModel(
                row.Id,
                row.WorkDate,
                row.StartUtc is null ? null : TimeOnly.FromDateTime(clock.ToLocal(row.StartUtc.Value)),
                row.EndUtc is null ? null : TimeOnly.FromDateTime(clock.ToLocal(row.EndUtc.Value)),
                row.DurationMinutes,
                row.ClientName,
                row.ProjectName,
                row.TaskName,
                row.Description,
                row.IsBillable,
                row.HourlyRate,
                MoneyCalculator.Amount(row.DurationMinutes, row.HourlyRate),
                row.Source))
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.StartTime ?? TimeOnly.MaxValue)
            .ThenBy(entry => entry.Id)
            .ToList();

        var billable = entries.Where(entry => entry.IsBillable).ToList();

        return new TimeEntryWeekModel(
            weekStart,
            weekEnd,
            entries,
            entries.Sum(entry => entry.DurationMinutes),
            billable.Sum(entry => entry.DurationMinutes),
            billable.Sum(entry => entry.Amount ?? 0m));
    }

    public async Task<IReadOnlyList<TaskOptionModel>> GetTaskOptionsAsync(
        CurrentUser user,
        int? includeTaskId,
        CancellationToken cancellationToken = default)
    {
        return await context.ProjectTasks
            .AsNoTracking()
            .Where(task => task.Id == includeTaskId
                || (!task.IsArchived
                    && !task.Project.IsArchived
                    && !task.Project.Client.IsArchived
                    && task.Project.Members.Any(member => member.UserId == user.Id)))
            .OrderBy(task => task.Project.Client.Name)
            .ThenBy(task => task.Project.Name)
            .ThenBy(task => task.Name)
            .Select(task => new TaskOptionModel(
                task.Id,
                task.Project.Client.Name + " / " + task.Project.Name,
                task.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<TimeEntryFormModel>> GetForEditAsync(
        int id,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindOwnEntryAsync(id, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup.ErrorKind == ServiceErrorKind.NotFound
                ? ServiceResult<TimeEntryFormModel>.NotFound(lookup.Error!)
                : ServiceResult<TimeEntryFormModel>.Forbidden(lookup.Error!);
        }

        var entry = lookup.Value!;
        var hasTimes = entry.StartUtc is not null && entry.EndUtc is not null;

        return ServiceResult<TimeEntryFormModel>.Success(new TimeEntryFormModel
        {
            ProjectTaskId = entry.ProjectTaskId,
            WorkDate = entry.WorkDate,
            StartTime = hasTimes ? TimeOnly.FromDateTime(clock.ToLocal(entry.StartUtc!.Value)) : null,
            EndTime = hasTimes ? TimeOnly.FromDateTime(clock.ToLocal(entry.EndUtc!.Value)) : null,
            Hours = hasTimes ? null : entry.DurationMinutes / 60,
            Minutes = hasTimes ? null : entry.DurationMinutes % 60,
            Description = entry.Description,
            IsBillable = entry.IsBillable,
        });
    }

    public async Task<ServiceResult<int>> CreateAsync(
        TimeEntryFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var task = await GetTaskInfoAsync(model.ProjectTaskId, user, currentTaskId: null, cancellationToken);

        if (task is null)
        {
            return ServiceResult<int>.Failure(TaskNotAvailableError);
        }

        var timing = await CalculateTimingAsync(model, user, excludeEntryId: null, cancellationToken);

        if (!timing.Succeeded)
        {
            return ServiceResult<int>.Failure(timing.Error!);
        }

        var userDefaultRate = await GetUserDefaultRateAsync(user, cancellationToken);

        var entry = new TimeEntry
        {
            UserId = user.Id,
            ProjectTaskId = model.ProjectTaskId,
            WorkDate = model.WorkDate,
            StartUtc = timing.Value!.StartUtc,
            EndUtc = timing.Value.EndUtc,
            DurationMinutes = timing.Value.DurationMinutes,
            Description = Normalize(model.Description),
            IsBillable = model.IsBillable && task.ProjectIsBillable,
            HourlyRate = HourlyRateResolver.Resolve(task.MemberRate, task.ProjectRate, userDefaultRate),
            Source = TimeEntrySource.Manual,
        };

        context.TimeEntries.Add(entry);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(entry.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        TimeEntryFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default)
    {
        var lookup = await FindOwnEntryAsync(id, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup;
        }

        var entry = lookup.Value!;
        var task = await GetTaskInfoAsync(model.ProjectTaskId, user, entry.ProjectTaskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult.Failure(TaskNotAvailableError);
        }

        var timing = await CalculateTimingAsync(model, user, id, cancellationToken);

        if (!timing.Succeeded)
        {
            return timing;
        }

        if (entry.ProjectTaskId != model.ProjectTaskId)
        {
            var userDefaultRate = await GetUserDefaultRateAsync(user, cancellationToken);
            entry.HourlyRate = HourlyRateResolver.Resolve(task.MemberRate, task.ProjectRate, userDefaultRate);
            entry.ProjectTaskId = model.ProjectTaskId;
        }

        entry.WorkDate = model.WorkDate;
        entry.StartUtc = timing.Value!.StartUtc;
        entry.EndUtc = timing.Value.EndUtc;
        entry.DurationMinutes = timing.Value.DurationMinutes;
        entry.Description = Normalize(model.Description);
        entry.IsBillable = model.IsBillable && task.ProjectIsBillable;

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var lookup = await FindOwnEntryAsync(id, user, cancellationToken);

        if (!lookup.Succeeded)
        {
            return lookup;
        }

        context.TimeEntries.Remove(lookup.Value!);
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult<TimeEntry>> FindOwnEntryAsync(int id, CurrentUser user, CancellationToken cancellationToken)
    {
        var entry = await context.TimeEntries.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

        if (entry is null)
        {
            return ServiceResult<TimeEntry>.NotFound(NotFoundError);
        }

        return entry.UserId == user.Id
            ? ServiceResult<TimeEntry>.Success(entry)
            : ServiceResult<TimeEntry>.Forbidden(ForbiddenError);
    }

    private async Task<TaskInfo?> GetTaskInfoAsync(
        int taskId,
        CurrentUser user,
        int? currentTaskId,
        CancellationToken cancellationToken)
    {
        var task = await context.ProjectTasks
            .AsNoTracking()
            .Where(task => task.Id == taskId)
            .Select(task => new
            {
                IsActive = !task.IsArchived && !task.Project.IsArchived && !task.Project.Client.IsArchived,
                ProjectRate = task.Project.HourlyRate,
                task.Project.IsBillable,
                Membership = task.Project.Members
                    .Where(member => member.UserId == user.Id)
                    .Select(member => new { member.HourlyRate })
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null || task.Membership is null)
        {
            return null;
        }

        if (!task.IsActive && taskId != currentTaskId)
        {
            return null;
        }

        return new TaskInfo(task.Membership.HourlyRate, task.ProjectRate, task.IsBillable);
    }

    private async Task<ServiceResult<Timing>> CalculateTimingAsync(
        TimeEntryFormModel model,
        CurrentUser user,
        int? excludeEntryId,
        CancellationToken cancellationToken)
    {
        if (model.StartTime.HasValue != model.EndTime.HasValue)
        {
            return ServiceResult<Timing>.Failure(StartEndPairError);
        }

        if (model.StartTime is { } startTime && model.EndTime is { } endTime)
        {
            var endDate = endTime <= startTime ? model.WorkDate.AddDays(1) : model.WorkDate;
            var startUtc = clock.ToUtc(model.WorkDate, startTime);
            var endUtc = clock.ToUtc(endDate, endTime);
            var minutes = (int)Math.Round((endUtc - startUtc).TotalMinutes);

            if (!IsValidDuration(minutes))
            {
                return ServiceResult<Timing>.Failure(DurationRangeError);
            }

            var overlaps = await context.TimeEntries.AnyAsync(
                entry => entry.UserId == user.Id
                    && entry.Id != excludeEntryId
                    && entry.StartUtc != null
                    && entry.StartUtc < endUtc
                    && startUtc < entry.EndUtc,
                cancellationToken);

            return overlaps
                ? ServiceResult<Timing>.Failure(OverlapError)
                : ServiceResult<Timing>.Success(new Timing(startUtc, endUtc, minutes));
        }

        if (model.Hours is null && model.Minutes is null)
        {
            return ServiceResult<Timing>.Failure(DurationRequiredError);
        }

        var duration = ((model.Hours ?? 0) * 60) + (model.Minutes ?? 0);

        return IsValidDuration(duration)
            ? ServiceResult<Timing>.Success(new Timing(null, null, duration))
            : ServiceResult<Timing>.Failure(DurationRangeError);
    }

    private Task<decimal?> GetUserDefaultRateAsync(CurrentUser user, CancellationToken cancellationToken)
    {
        return context.Users
            .Where(candidate => candidate.Id == user.Id)
            .Select(candidate => candidate.DefaultHourlyRate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool IsValidDuration(int minutes)
    {
        return minutes >= EntityConstants.TimeEntry.MinDurationMinutes
            && minutes <= EntityConstants.TimeEntry.MaxDurationMinutes;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed record TaskInfo(decimal? MemberRate, decimal? ProjectRate, bool ProjectIsBillable);

    private sealed record Timing(DateTime? StartUtc, DateTime? EndUtc, int DurationMinutes);
}
