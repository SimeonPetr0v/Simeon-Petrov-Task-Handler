using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHandler.Data.Constants;
using TaskHandler.Services.Clients.Contracts;
using TaskHandler.Services.Clients.Models;
using TaskHandler.Services.Common;
using TaskHandler.Web.Infrastructure;
using TaskHandler.Web.Models.Clients;

namespace TaskHandler.Web.Controllers;

[Authorize(Roles = RoleNames.Administrator + "," + RoleNames.Manager)]
public class ClientsController(IClientService clientService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(bool showArchived = false, CancellationToken cancellationToken = default)
    {
        var clients = await clientService.GetAllAsync(showArchived, cancellationToken);
        return View(new ClientIndexViewModel(clients, showArchived));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClientFormModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(ClientFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await clientService.CreateAsync(model, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(ClientFormModel.Name), result.Error!);
            return View(model);
        }

        TempData[TempDataKeys.Success] = $"Клиентът „{model.Name.Trim()}“ е създаден.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await clientService.GetForEditAsync(id, cancellationToken);

        if (model is null)
        {
            return NotFound();
        }

        ViewData["ClientId"] = id;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ClientFormModel model, CancellationToken cancellationToken)
    {
        ViewData["ClientId"] = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await clientService.UpdateAsync(id, model, cancellationToken);

        if (result.ErrorKind == ServiceErrorKind.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(ClientFormModel.Name), result.Error!);
            return View(model);
        }

        TempData[TempDataKeys.Success] = $"Клиентът „{model.Name.Trim()}“ е обновен.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        var result = await clientService.SetArchivedAsync(id, isArchived: true, cancellationToken);
        SetStatusMessage(result.Succeeded, "Клиентът е архивиран.", result.Error);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        var result = await clientService.SetArchivedAsync(id, isArchived: false, cancellationToken);
        SetStatusMessage(result.Succeeded, "Клиентът е възстановен.", result.Error);
        return RedirectToAction(nameof(Index), new { showArchived = true });
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await clientService.DeleteAsync(id, cancellationToken);
        SetStatusMessage(result.Succeeded, "Клиентът е изтрит.", result.Error);
        return RedirectToAction(nameof(Index), new { showArchived = true });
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
