using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Tasks.Contracts;
using TaskHandler.Services.Projects.Tasks.Models;
using TaskHandler.Web.Infrastructure;

namespace TaskHandler.Web.Controllers;

[Authorize(Roles = RoleNames.Administrator + "," + RoleNames.Manager)]
[Route("Projects/{projectId:int}/Tasks")]
public class ProjectTasksController(IProjectTaskService taskService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int projectId, bool showArchived = false, CancellationToken cancellationToken = default)
    {
        var result = await taskService.GetAsync(projectId, showArchived, User.ToCurrentUser(), cancellationToken);

        return result.Succeeded ? View(result.Value) : ToErrorResult(result);
    }

    [HttpGet("Create")]
    public IActionResult Create(int projectId)
    {
        ViewData["ProjectId"] = projectId;
        return View(new ProjectTaskFormModel());
    }

    [HttpPost("Create")]
    public async Task<IActionResult> Create(int projectId, ProjectTaskFormModel model, CancellationToken cancellationToken)
    {
        ViewData["ProjectId"] = projectId;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await taskService.CreateAsync(projectId, model, User.ToCurrentUser(), cancellationToken);

        if (result.ErrorKind is ServiceErrorKind.NotFound or ServiceErrorKind.Forbidden)
        {
            return ToErrorResult(result);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData[TempDataKeys.Success] = $"Задачата „{model.Name.Trim()}“ е създадена.";
        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpGet("{taskId:int}/Edit")]
    public async Task<IActionResult> Edit(int projectId, int taskId, CancellationToken cancellationToken)
    {
        var result = await taskService.GetForEditAsync(projectId, taskId, User.ToCurrentUser(), cancellationToken);

        if (!result.Succeeded)
        {
            return ToErrorResult(result);
        }

        ViewData["ProjectId"] = projectId;
        ViewData["TaskId"] = taskId;
        return View(result.Value);
    }

    [HttpPost("{taskId:int}/Edit")]
    public async Task<IActionResult> Edit(
        int projectId,
        int taskId,
        ProjectTaskFormModel model,
        CancellationToken cancellationToken)
    {
        ViewData["ProjectId"] = projectId;
        ViewData["TaskId"] = taskId;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await taskService.UpdateAsync(projectId, taskId, model, User.ToCurrentUser(), cancellationToken);

        if (result.ErrorKind is ServiceErrorKind.NotFound or ServiceErrorKind.Forbidden)
        {
            return ToErrorResult(result);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData[TempDataKeys.Success] = $"Задачата „{model.Name.Trim()}“ е обновена.";
        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost("{taskId:int}/Archive")]
    public async Task<IActionResult> Archive(int projectId, int taskId, CancellationToken cancellationToken)
    {
        var result = await taskService.SetArchivedAsync(projectId, taskId, isArchived: true, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Задачата е архивирана.", showArchived: false);
    }

    [HttpPost("{taskId:int}/Restore")]
    public async Task<IActionResult> Restore(int projectId, int taskId, CancellationToken cancellationToken)
    {
        var result = await taskService.SetArchivedAsync(projectId, taskId, isArchived: false, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Задачата е възстановена.", showArchived: true);
    }

    [HttpPost("{taskId:int}/Delete")]
    public async Task<IActionResult> Delete(int projectId, int taskId, CancellationToken cancellationToken)
    {
        var result = await taskService.DeleteAsync(projectId, taskId, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Задачата е изтрита.", showArchived: true);
    }

    private IActionResult AfterAction(ServiceResult result, int projectId, string successMessage, bool showArchived)
    {
        if (result.ErrorKind is ServiceErrorKind.NotFound or ServiceErrorKind.Forbidden)
        {
            return ToErrorResult(result);
        }

        if (result.Succeeded)
        {
            TempData[TempDataKeys.Success] = successMessage;
        }
        else
        {
            TempData[TempDataKeys.Error] = result.Error;
        }

        return RedirectToAction(nameof(Index), new { projectId, showArchived });
    }

    private IActionResult ToErrorResult(ServiceResult result)
    {
        return result.ErrorKind == ServiceErrorKind.Forbidden ? Forbid() : NotFound();
    }
}
