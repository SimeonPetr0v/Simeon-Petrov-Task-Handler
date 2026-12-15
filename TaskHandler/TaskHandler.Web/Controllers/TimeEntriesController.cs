using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TaskHandler.Services.Common;
using TaskHandler.Services.Common.Contracts;
using TaskHandler.Services.TimeEntries.Contracts;
using TaskHandler.Services.TimeEntries.Models;
using TaskHandler.Web.Infrastructure;
using TaskHandler.Web.Models.TimeEntries;

namespace TaskHandler.Web.Controllers;

[Authorize]
public class TimeEntriesController(ITimeEntryService timeEntryService, IAppClock clock) : Controller
{
    private const string TaskOptionsKey = "TaskOptions";

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? week, CancellationToken cancellationToken)
    {
        var today = clock.Today();
        var model = await timeEntryService.GetWeekAsync(User.ToCurrentUser(), week ?? today, cancellationToken);

        return View(new TimeEntryIndexViewModel(model, today));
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
        var groups = new Dictionary<string, SelectListGroup>();

        ViewData[TaskOptionsKey] = options
            .Select(option =>
            {
                if (!groups.TryGetValue(option.Group, out var group))
                {
                    group = new SelectListGroup { Name = option.Group };
                    groups[option.Group] = group;
                }

                return new SelectListItem(option.TaskName, option.TaskId.ToString()) { Group = group };
            })
            .ToList();
    }
}
