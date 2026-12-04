
using BiogasApp.Epc.Business;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Authorization;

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
    [RequiresView]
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

    [HttpGet]
    public async Task<IActionResult> Editor(long projectId, long? layoutId, CancellationToken cancellationToken)
    {
        var model = await _layouts.GetEditorAsync(projectId, layoutId, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> GenerateDraft(
    [FromBody] EpcGenerateLayoutRequest request,
        CancellationToken cancellationToken)
    {
        var projectId = request is null ? 0 : EpcIdCodec.Decode(request.ProjectId);
        if (projectId == 0) return BadRequest(new { success = false, message = "Invalid project." });

        try
        {
            return Json(await _layouts.GenerateDraftAsync(projectId, request!.LockedItems, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> Evaluate([FromBody] LayoutDto layout, CancellationToken cancellationToken)
    {
        var projectId = layout is null ? 0 : EpcIdCodec.Decode(layout.ProjectId);
        if (projectId == 0) return BadRequest(new { success = false, message = "Invalid project." });

        try
        {
            return Json(await _layouts.EvaluateAsync(projectId, layout!, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVersion([FromBody] LayoutDto layout, CancellationToken cancellationToken)
    {
        var projectId = layout is null ? 0 : EpcIdCodec.Decode(layout.ProjectId);
        if (projectId == 0) return BadRequest(new { success = false, message = "Invalid project." });

        try
        {
            return Json(await _layouts.SaveVersionAsync(projectId, layout!, User.Identity?.Name, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Version(Guid id, CancellationToken cancellationToken)
    {
        var layoutId = EpcIdCodec.Decode(id);
        if (layoutId == 0) return NotFound();

        try
        {
            var layout = await _layouts.GetVersionAsync(layoutId, cancellationToken);
            return layout is null ? NotFound() : Json(layout);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVersion(Guid id, CancellationToken cancellationToken)
    {
        var layoutId = EpcIdCodec.Decode(id);
        if (layoutId == 0) return NotFound();

        var deleted = await _layouts.DeleteVersionAsync(layoutId, cancellationToken);
        return deleted ? Json(new { success = true }) : NotFound();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> DownloadDxf(Guid id, CancellationToken cancellationToken)
    {
        var layoutId = EpcIdCodec.Decode(id);
        if (layoutId == 0) return NotFound();

        var layout = await _layouts.GetAsync(layoutId, cancellationToken);
        if (layout is null) return NotFound();

        return Json(new
        {
            success = true,
            fileName = $"site-layout-v{layout.VersionNo}.dxf",
            downloadUrl = Url.Action(nameof(DxfFile), new { area = "Epc", id })
        });
    }

    [HttpGet]
    public async Task<IActionResult> DxfFile(Guid id, CancellationToken cancellationToken)
    {
        var layoutId = EpcIdCodec.Decode(id);
        if (layoutId == 0) return NotFound();

        try
        {
            var file = await _layouts.ExportDxfAsync(layoutId, User.Identity?.Name, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SaveEquipment()
        => BadRequest(new { success = false, message = "Equipment comes from the project calculation and cannot be edited here." });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteEquipment(Guid id)
        => BadRequest(new { success = false, message = "Equipment comes from the project calculation and cannot be edited here." });


    public class EpcGenerateLayoutRequest
    {
        public Guid ProjectId { get; set; }

        public List<LayoutItemDto> LockedItems { get; set; } = new();
    }
}



