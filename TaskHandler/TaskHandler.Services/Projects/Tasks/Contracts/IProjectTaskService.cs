using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Tasks.Models;

namespace TaskHandler.Services.Projects.Tasks.Contracts;

public interface IProjectTaskService
{
    Task<ServiceResult<ProjectTasksPageModel>> GetAsync(
        int projectId,
        bool includeArchived,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectTaskFormModel>> GetForEditAsync(
        int projectId,
        int taskId,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(
        int projectId,
        ProjectTaskFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(
        int projectId,
        int taskId,
        ProjectTaskFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> SetArchivedAsync(
        int projectId,
        int taskId,
        bool isArchived,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(
        int projectId,
        int taskId,
        CurrentUser user,
        CancellationToken cancellationToken = default);
}
