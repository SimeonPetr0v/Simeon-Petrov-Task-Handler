using TaskHandler.Services.Common;
using TaskHandler.Services.TimeEntries.Models;

namespace TaskHandler.Services.TimeEntries.Contracts;

public interface ITimeEntryService
{
    Task<TimeEntryWeekModel> GetWeekAsync(
        CurrentUser user,
        DateOnly anyDayOfWeek,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskOptionModel>> GetTaskOptionsAsync(
        CurrentUser user,
        int? includeTaskId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TimeEntryFormModel>> GetForEditAsync(
        int id,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(
        TimeEntryFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(
        int id,
        TimeEntryFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(
        int id,
        CurrentUser user,
        CancellationToken cancellationToken = default);
}
