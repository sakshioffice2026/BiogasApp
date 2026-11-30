using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class DrawingController : Controller
{
    private readonly IDrawingService _drawings;

    public DrawingController(IDrawingService drawings)
    {
        _drawings = drawings;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long projectId, CancellationToken cancellationToken)
    {
        var model = await _drawings.GetByProjectAsync(projectId, null, cancellationToken);

        ViewBag.ProjectId = projectId;
        ViewBag.PfdType = (int)DrawingType.Pfd;

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GeneratePfd(long projectId, CancellationToken cancellationToken)
    {
        try
        {
            await _drawings.GeneratePfdAsync(projectId, User.Identity?.Name, cancellationToken);
            TempData["Success"] = "PFD generated.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GenerateEquipmentList(long projectId, CancellationToken cancellationToken)
        => GenerateAsync(projectId, "Equipment list generated.",
            () => _drawings.GenerateEquipmentListAsync(projectId, User.Identity?.Name, cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GenerateInstrumentSchedule(long projectId, CancellationToken cancellationToken)
        => GenerateAsync(projectId, "Instrument schedule generated.",
            () => _drawings.GenerateInstrumentScheduleAsync(projectId, User.Identity?.Name, cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GenerateHydraulicProfile(long projectId, CancellationToken cancellationToken)
        => GenerateAsync(projectId, "Hydraulic profile generated.",
            () => _drawings.GenerateHydraulicProfileAsync(projectId, User.Identity?.Name, cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GenerateElectricalLoadList(long projectId, CancellationToken cancellationToken)
        => GenerateAsync(projectId, "Electrical load list generated.",
            () => _drawings.GenerateElectricalLoadListAsync(projectId, User.Identity?.Name, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Register(long projectId, CancellationToken cancellationToken)
    {
        var model = await _drawings.GetByProjectAsync(projectId, null, cancellationToken);

        ViewBag.ProjectId = projectId;

        return View(model);
    }

    private async Task<IActionResult> GenerateAsync(long projectId, string successMessage, Func<Task> generate)
    {
        try
        {
            await generate();
            TempData["Success"] = successMessage;
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { projectId });
    }
    [HttpGet]
    public async Task<IActionResult> Download(long id, CancellationToken cancellationToken)
    {
        var file = await _drawings.GetFileAsync(id, cancellationToken);
        if (file is null) return NotFound();

        return File(file.Content, file.ContentType, file.FileName);
    }
}
