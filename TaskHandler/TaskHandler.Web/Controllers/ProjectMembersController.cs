using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Common;
using TaskHandler.Services.Projects.Members.Contracts;
using TaskHandler.Services.Projects.Members.Models;
using TaskHandler.Web.Infrastructure;

namespace TaskHandler.Web.Controllers;

[Authorize(Roles = RoleNames.Administrator + "," + RoleNames.Manager)]
[Route("Projects/{projectId:int}/Members")]
public class ProjectMembersController(IProjectMemberService memberService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int projectId, CancellationToken cancellationToken)
    {
        var result = await memberService.GetAsync(projectId, User.ToCurrentUser(), cancellationToken);

        if (!result.Succeeded)
        {
            return ToErrorResult(result);
        }

        return View(result.Value);
    }

    [HttpPost("Add")]
    public async Task<IActionResult> Add(int projectId, ProjectMemberFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[TempDataKeys.Error] = FirstModelError();
            return RedirectToAction(nameof(Index), new { projectId });
        }

        var result = await memberService.AddAsync(projectId, model, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Участникът е добавен.");
    }

    [HttpPost("{userId}/Update")]
    public async Task<IActionResult> Update(
        int projectId,
        string userId,
        ProjectMemberFormModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[TempDataKeys.Error] = FirstModelError();
            return RedirectToAction(nameof(Index), new { projectId });
        }

        var result = await memberService.UpdateAsync(projectId, userId, model, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Участникът е обновен.");
    }

    [HttpPost("{userId}/Remove")]
    public async Task<IActionResult> Remove(int projectId, string userId, CancellationToken cancellationToken)
    {
        var result = await memberService.RemoveAsync(projectId, userId, User.ToCurrentUser(), cancellationToken);
        return AfterAction(result, projectId, "Участникът е премахнат от проекта.");
    }

    private IActionResult AfterAction(ServiceResult result, int projectId, string successMessage)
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

        return RedirectToAction(nameof(Index), new { projectId });
    }

    private IActionResult ToErrorResult(ServiceResult result)
    {
        return result.ErrorKind == ServiceErrorKind.Forbidden ? Forbid() : NotFound();
    }

    private string FirstModelError()
    {
        return ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(message => !string.IsNullOrEmpty(message))
            ?? "Невалидни данни.";
    }
}
