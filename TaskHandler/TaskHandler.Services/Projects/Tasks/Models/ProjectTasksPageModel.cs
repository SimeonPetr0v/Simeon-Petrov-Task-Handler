namespace TaskHandler.Services.Projects.Tasks.Models;

public record ProjectTasksPageModel(
    int ProjectId,
    string ProjectName,
    string ClientName,
    bool ProjectIsArchived,
    bool ShowArchived,
    IReadOnlyList<ProjectTaskListItemModel> Tasks);
