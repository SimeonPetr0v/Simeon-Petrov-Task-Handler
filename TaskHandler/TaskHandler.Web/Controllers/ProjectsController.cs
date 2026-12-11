using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Contracts;
using TaskHandler.Services.Projects.Models;
using TaskHandler.Web.Infrastructure;
using TaskHandler.Web.Models.Projects;

namespace TaskHandler.Web.Controllers;

[Authorize(Roles = RoleNames.Administrator + "," + RoleNames.Manager)]
public class ProjectsController(IProjectService projectService) : Controller
{
    private const string ClientOptionsKey = "ClientOptions";

    [HttpGet]
    public async Task<IActionResult> Index(
        bool showArchived = false,
        int? clientId = null,
        CancellationToken cancellationToken = default)
    {
        var projects = await projectService.GetAllAsync(User.ToCurrentUser(), showArchived, clientId, cancellationToken);
        var clients = await projectService.GetClientOptionsAsync(clientId, cancellationToken);

        return View(new ProjectIndexViewModel(projects, showArchived, clientId, ToSelectList(clients, clientId)));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clientId, CancellationToken cancellationToken)
    {
        var model = new ProjectFormModel { ClientId = clientId ?? 0 };
        await LoadClientOptionsAsync(model.ClientId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProjectFormModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await projectService.CreateAsync(model, User.ToCurrentUser(), cancellationToken);

            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = $"Проектът „{model.Name.Trim()}“ е създаден.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadClientOptionsAsync(model.ClientId, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await projectService.GetForEditAsync(id, User.ToCurrentUser(), cancellationToken);

        if (!result.Succeeded)
        {
            return ToErrorResult(result);
        }

        ViewData["ProjectId"] = id;
        await LoadClientOptionsAsync(result.Value!.ClientId, cancellationToken);
        return View(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ProjectFormModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await projectService.UpdateAsync(id, model, User.ToCurrentUser(), cancellationToken);

            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = $"Проектът „{model.Name.Trim()}“ е обновен.";
                return RedirectToAction(nameof(Index));
            }

            if (result.ErrorKind != ServiceErrorKind.Validation)
            {
                return ToErrorResult(result);
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        ViewData["ProjectId"] = id;
        await LoadClientOptionsAsync(model.ClientId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        var result = await projectService.SetArchivedAsync(id, isArchived: true, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, "Проектът е архивиран.", showArchived: false);
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        var result = await projectService.SetArchivedAsync(id, isArchived: false, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, "Проектът е възстановен.", showArchived: true);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await projectService.DeleteAsync(id, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, "Проектът е изтрит.", showArchived: true);
    }

    private IActionResult AfterAction(ServiceResult result, string successMessage, bool showArchived)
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

        return RedirectToAction(nameof(Index), new { showArchived });
    }

    private IActionResult ToErrorResult(ServiceResult result)
    {
        return result.ErrorKind == ServiceErrorKind.Forbidden ? Forbid() : NotFound();
    }

    private async Task LoadClientOptionsAsync(int selectedClientId, CancellationToken cancellationToken)
    {
        var selected = selectedClientId > 0 ? selectedClientId : (int?)null;
        var clients = await projectService.GetClientOptionsAsync(selected, cancellationToken);
        ViewData[ClientOptionsKey] = ToSelectList(clients, selected);
    }

    private static IEnumerable<SelectListItem> ToSelectList(IEnumerable<SelectOptionModel> options, int? selectedId)
    {
        var selected = selectedId?.ToString();

        return options
            .Select(option => new SelectListItem(option.Text, option.Value, option.Value == selected))
            .ToList();
    }
}
