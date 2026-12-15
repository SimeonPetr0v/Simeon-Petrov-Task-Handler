using TaskHandler.Data.Enums;

namespace TaskHandler.Services.TimeEntries.Models;

public record TimeEntryListItemModel(
    int Id,
    DateOnly WorkDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    int DurationMinutes,
    string ClientName,
    string ProjectName,
    string TaskName,
    string? Description,
    bool IsBillable,
    decimal? HourlyRate,
    decimal? Amount,
    TimeEntrySource Source);
