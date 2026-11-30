using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class LayoutController : Controller
{
    private readonly ILayoutService _layouts;
    private readonly IProjectService _projects;

    public LayoutController(ILayoutService layouts, IProjectService projects)
    {
        _layouts = layouts;
        _projects = projects;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long projectId, long? layoutId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        var model = layoutId.HasValue
            ? await _layouts.GetAsync(layoutId.Value, cancellationToken)
            : await _layouts.GetLatestAsync(projectId, cancellationToken);

        if (layoutId.HasValue && (model is null || model.ProjectId != projectId)) return NotFound();

        ViewBag.ProjectId = projectId;
        ViewBag.ProjectName = project.Name;
        ViewBag.Versions = await _layouts.GetVersionsAsync(projectId, cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(long projectId, CancellationToken cancellationToken)
    {
        try
        {
            var layout = await _layouts.GenerateAsync(projectId, User.Identity?.Name, cancellationToken);
            TempData["Success"] = $"Layout version {layout.VersionNo} generated.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        long projectId,
        long layoutId,
        List<SiteLayoutItemDto> items,
        CancellationToken cancellationToken)
    {
        var source = await _layouts.GetAsync(layoutId, cancellationToken);
        if (source is null || source.ProjectId != projectId) return NotFound();

        var invalid = !ModelState.IsValid
            && ModelState.Any(x => x.Key.StartsWith("items", StringComparison.OrdinalIgnoreCase)
                                   && !x.Key.EndsWith(nameof(SiteLayoutItemDto.TagNo))
                                   && !x.Key.EndsWith(nameof(SiteLayoutItemDto.Name))
                                   && x.Value?.Errors.Count > 0);

        if (invalid)
        {
            TempData["Error"] = "Enter valid numbers for position and rotation.";
            return RedirectToAction(nameof(Index), new { projectId, layoutId });
        }

        try
        {
            var saved = await _layouts.SaveItemsAsync(layoutId, items, User.Identity?.Name, cancellationToken);
            TempData["Success"] = $"Layout version {saved.VersionNo} saved.";
            return RedirectToAction(nameof(Index), new { projectId, layoutId = saved.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { projectId, layoutId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportDxf(long projectId, long layoutId, CancellationToken cancellationToken)
    {
        var source = await _layouts.GetAsync(layoutId, cancellationToken);
        if (source is null || source.ProjectId != projectId) return NotFound();

        try
        {
            var file = await _layouts.ExportDxfAsync(layoutId, User.Identity?.Name, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { projectId, layoutId });
        }
    }
}
