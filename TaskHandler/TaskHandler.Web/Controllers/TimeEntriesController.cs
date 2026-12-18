using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHandler.Services.Common;
using TaskHandler.Services.Common.Contracts;
using TaskHandler.Services.TimeEntries.Contracts;
using TaskHandler.Services.TimeEntries.Models;
using TaskHandler.Services.Timer.Contracts;
using TaskHandler.Web.Infrastructure;
using TaskHandler.Web.Models.TimeEntries;

namespace TaskHandler.Web.Controllers;

[Authorize]
public class TimeEntriesController(
    ITimeEntryService timeEntryService,
    ITimerService timerService,
    IAppClock clock) : Controller
{
    private const string TaskOptionsKey = "TaskOptions";

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? week, CancellationToken cancellationToken)
    {
        var user = User.ToCurrentUser();
        var today = clock.Today();
        var model = await timeEntryService.GetWeekAsync(user, week ?? today, cancellationToken);
        var runningTimer = await timerService.GetRunningAsync(user, cancellationToken);
        var taskOptions = runningTimer is null
            ? (await timeEntryService.GetTaskOptionsAsync(user, null, cancellationToken)).ToGroupedSelectList()
            : [];

        return View(new TimeEntryIndexViewModel(model, today, runningTimer, taskOptions));
    }

    [HttpGet]
    public async Task<IActionResult> Create(DateOnly? date, CancellationToken cancellationToken)
    {
        var model = new TimeEntryFormModel { WorkDate = date ?? clock.Today() };
        await LoadTaskOptionsAsync(null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TimeEntryFormModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await timeEntryService.CreateAsync(model, User.ToCurrentUser(), cancellationToken);

            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = "Записът е добавен.";
                return RedirectToAction(nameof(Index), new { week = model.WorkDate.ToString("yyyy-MM-dd") });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadTaskOptionsAsync(null, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await timeEntryService.GetForEditAsync(id, User.ToCurrentUser(), cancellationToken);

        if (!result.Succeeded)
        {
            return ToErrorResult(result);
        }

        ViewData["EntryId"] = id;
        await LoadTaskOptionsAsync(result.Value!.ProjectTaskId, cancellationToken);
        return View(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, TimeEntryFormModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await timeEntryService.UpdateAsync(id, model, User.ToCurrentUser(), cancellationToken);

            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = "Записът е обновен.";
                return RedirectToAction(nameof(Index), new { week = model.WorkDate.ToString("yyyy-MM-dd") });
            }

            if (result.ErrorKind != ServiceErrorKind.Validation)
            {
                return ToErrorResult(result);
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        ViewData["EntryId"] = id;
        await LoadTaskOptionsAsync(model.ProjectTaskId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, DateOnly? week, CancellationToken cancellationToken)
    {
        var result = await timeEntryService.DeleteAsync(id, User.ToCurrentUser(), cancellationToken);

        if (!result.Succeeded)
        {
            return ToErrorResult(result);
        }

        TempData[TempDataKeys.Success] = "Записът е изтрит.";
        return RedirectToAction(nameof(Index), new { week = week?.ToString("yyyy-MM-dd") });
    }

    private IActionResult ToErrorResult(ServiceResult result)
    {
        return result.ErrorKind == ServiceErrorKind.Forbidden ? Forbid() : NotFound();
    }

    private async Task LoadTaskOptionsAsync(int? includeTaskId, CancellationToken cancellationToken)
    {
        var options = await timeEntryService.GetTaskOptionsAsync(User.ToCurrentUser(), includeTaskId, cancellationToken);
        ViewData[TaskOptionsKey] = options.ToGroupedSelectList();
    }
}
