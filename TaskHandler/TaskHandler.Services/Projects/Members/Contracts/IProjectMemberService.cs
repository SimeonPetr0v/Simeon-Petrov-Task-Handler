using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Members.Models;

namespace TaskHandler.Services.Projects.Members.Contracts;

public interface IProjectMemberService
{
    Task<ServiceResult<ProjectMembersPageModel>> GetAsync(
        int projectId,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> AddAsync(
        int projectId,
        ProjectMemberFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(
        int projectId,
        string memberUserId,
        ProjectMemberFormModel model,
        CurrentUser user,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> RemoveAsync(
        int projectId,
        string memberUserId,
        CurrentUser user,
        CancellationToken cancellationToken = default);
}
