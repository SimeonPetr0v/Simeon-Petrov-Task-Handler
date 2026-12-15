namespace TaskHandler.Services.TimeEntries.Models;

public record TimeEntryWeekModel(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    IReadOnlyList<TimeEntryListItemModel> Entries,
    int TotalMinutes,
    int BillableMinutes,
    decimal BillableAmount);
