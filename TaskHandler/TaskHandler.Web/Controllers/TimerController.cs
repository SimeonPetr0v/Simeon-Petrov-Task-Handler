using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHandler.Services.Timer.Contracts;
using TaskHandler.Services.Timer.Models;
using TaskHandler.Web.Infrastructure;

namespace TaskHandler.Web.Controllers;

[Authorize]
public class TimerController(ITimerService timerService) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Start(TimerStartModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[TempDataKeys.Error] = ModelState.Values
                .SelectMany(entry => entry.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrEmpty(message)) ?? "Невалидни данни.";

            return BackToTimeEntries();
        }

        var result = await timerService.StartAsync(model, User.ToCurrentUser(), cancellationToken);
        SetStatusMessage(result.Succeeded, "Таймерът е пуснат.", result.Error);
        return BackToTimeEntries();
    }

    [HttpPost]
    public async Task<IActionResult> Stop(CancellationToken cancellationToken)
    {
        var result = await timerService.StopAsync(User.ToCurrentUser(), cancellationToken);
        SetStatusMessage(result.Succeeded, "Таймерът е спрян и времето е записано.", result.Error);
        return BackToTimeEntries();
    }

    [HttpPost]
    public async Task<IActionResult> Discard(CancellationToken cancellationToken)
    {
        var result = await timerService.DiscardAsync(User.ToCurrentUser(), cancellationToken);
        SetStatusMessage(result.Succeeded, "Таймерът е отказан. Не е създаден запис.", result.Error);
        return BackToTimeEntries();
    }

    private IActionResult BackToTimeEntries()
    {
        return RedirectToAction("Index", "TimeEntries");
    }

    private void SetStatusMessage(bool succeeded, string successMessage, string? error)
    {
        if (succeeded)
        {
            TempData[TempDataKeys.Success] = successMessage;
        }
        else
        {
            TempData[TempDataKeys.Error] = error;
        }
    }
}
