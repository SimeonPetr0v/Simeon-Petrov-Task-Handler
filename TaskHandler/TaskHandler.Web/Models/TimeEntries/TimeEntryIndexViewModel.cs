using Microsoft.AspNetCore.Mvc.Rendering;
using TaskHandler.Services.TimeEntries.Models;
using TaskHandler.Services.Timer.Models;

namespace TaskHandler.Web.Models.TimeEntries;

public record TimeEntryIndexViewModel(
    TimeEntryWeekModel Week,
    DateOnly Today,
    RunningTimerModel? RunningTimer,
    IReadOnlyList<SelectListItem> TaskOptions);
