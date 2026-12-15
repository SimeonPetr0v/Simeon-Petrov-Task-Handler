using TaskHandler.Services.TimeEntries.Models;

namespace TaskHandler.Web.Models.TimeEntries;

public record TimeEntryIndexViewModel(TimeEntryWeekModel Week, DateOnly Today);
