namespace TaskHandler.Services.Timer.Models;

public record RunningTimerModel(
    int ProjectTaskId,
    string TaskName,
    string ProjectName,
    string ClientName,
    DateTime StartedOnUtc,
    DateTime StartedOnLocal,
    long ElapsedSeconds,
    string? Description,
    bool IsBillable);
