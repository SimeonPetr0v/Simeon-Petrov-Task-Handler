using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Models;

namespace TaskHandler.Services.Projects.Contracts;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectListItemModel>> GetAllAsync(
        CurrentUser user,
        bool includeArchived,
        int? clientId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectFormModel>> GetForEditAsync(int id, CurrentUser user, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SelectOptionModel>> GetClientOptionsAsync(int? selectedClientId, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(ProjectFormModel model, CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, ProjectFormModel model, CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult> SetArchivedAsync(int id, bool isArchived, CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CurrentUser user, CancellationToken cancellationToken = default);
}
