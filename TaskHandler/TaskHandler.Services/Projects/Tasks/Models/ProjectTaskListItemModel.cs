namespace TaskHandler.Services.Projects.Tasks.Models;

public record ProjectTaskListItemModel(
    int Id,
    string Name,
    string? Description,
    bool IsArchived,
    int TimeEntryCount);
