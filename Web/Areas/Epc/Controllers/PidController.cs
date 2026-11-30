using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class PidController : Controller
{
    private readonly IPidService _pids;
    private readonly IProjectService _projects;

    public PidController(IPidService pids, IProjectService projects)
    {
        _pids = pids;
        _projects = projects;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long projectId, long? pidDiagramId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        var versions = await _pids.GetVersionsAsync(projectId, cancellationToken);

        PidDiagramSummaryDto? selected = pidDiagramId.HasValue
            ? versions.FirstOrDefault(x => x.Id == pidDiagramId.Value)
            : versions.FirstOrDefault();

        if (pidDiagramId.HasValue && selected is null) return NotFound();

        ViewBag.ProjectId = projectId;
        ViewBag.ProjectName = project.Name;
        ViewBag.Versions = versions;
        ViewBag.Detail = selected is null
            ? null
            : await _pids.GetAsync(selected.Id, cancellationToken);

        return View(selected);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(long projectId, CancellationToken cancellationToken)
    {
        try
        {
            var diagram = await _pids.GenerateAsync(projectId, User.Identity?.Name, cancellationToken);
            TempData["Success"] = $"P&ID revision {diagram.RevisionNo} generated.";
            return RedirectToAction(nameof(Index), new { projectId, pidDiagramId = diagram.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        long projectId,
        long pidDiagramId,
        string? remarks,
        CancellationToken cancellationToken)
    {
        if (!await OwnsAsync(projectId, pidDiagramId, cancellationToken)) return NotFound();

        try
        {
            var diagram = await _pids.ApproveAsync(pidDiagramId, User.Identity?.Name, remarks, cancellationToken);
            TempData["Success"] = $"P&ID revision {diagram.RevisionNo} approved.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { projectId, pidDiagramId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportDxf(long projectId, long pidDiagramId, CancellationToken cancellationToken)
    {
        if (!await OwnsAsync(projectId, pidDiagramId, cancellationToken)) return NotFound();

        try
        {
            var file = await _pids.ExportDxfAsync(pidDiagramId, User.Identity?.Name, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { projectId, pidDiagramId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportPdf(long projectId, long pidDiagramId, CancellationToken cancellationToken)
    {
        if (!await OwnsAsync(projectId, pidDiagramId, cancellationToken)) return NotFound();

        try
        {
            var file = await _pids.ExportPdfAsync(pidDiagramId, User.Identity?.Name, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { projectId, pidDiagramId });
        }
    }

    private async Task<bool> OwnsAsync(long projectId, long pidDiagramId, CancellationToken cancellationToken)
    {
        var versions = await _pids.GetVersionsAsync(projectId, cancellationToken);
        return versions.Any(x => x.Id == pidDiagramId);
    }
}
