using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Rates;

namespace TaskHandler.Services.TimeEntries;

public static class TimeEntryRules
{
    public static async Task<TaskRateInfo?> GetTaskForUserAsync(
        ApplicationDbContext context,
        int taskId,
        string userId,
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
                    .Where(member => member.UserId == userId)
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

        return new TaskRateInfo(task.Membership.HourlyRate, task.ProjectRate, task.IsBillable);
    }

    public static async Task<decimal?> ResolveRateAsync(
        ApplicationDbContext context,
        TaskRateInfo task,
        string userId,
        CancellationToken cancellationToken)
    {
        var userDefaultRate = await context.Users
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => candidate.DefaultHourlyRate)
            .FirstOrDefaultAsync(cancellationToken);

        return HourlyRateResolver.Resolve(task.MemberRate, task.ProjectRate, userDefaultRate);
    }

    public static Task<bool> OverlapsAsync(
        ApplicationDbContext context,
        string userId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeEntryId,
        CancellationToken cancellationToken)
    {
        return context.TimeEntries.AnyAsync(
            entry => entry.UserId == userId
                && entry.Id != excludeEntryId
                && entry.StartUtc != null
                && entry.StartUtc < endUtc
                && startUtc < entry.EndUtc,
            cancellationToken);
    }

    public static bool IsValidDuration(int minutes)
    {
        return minutes >= EntityConstants.TimeEntry.MinDurationMinutes
            && minutes <= EntityConstants.TimeEntry.MaxDurationMinutes;
    }
}
