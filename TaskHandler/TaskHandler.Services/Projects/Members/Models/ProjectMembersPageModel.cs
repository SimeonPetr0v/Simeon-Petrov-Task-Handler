using TaskHandler.Services.Common;

namespace TaskHandler.Services.Projects.Members.Models;

public record ProjectMembersPageModel(
    int ProjectId,
    string ProjectName,
    string ClientName,
    decimal? ProjectHourlyRate,
    IReadOnlyList<ProjectMemberModel> Members,
    IReadOnlyList<SelectOptionModel> AvailableUsers);
