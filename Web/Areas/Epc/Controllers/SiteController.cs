using BiogasApp.Epc.Business;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Business.Layout;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
using BiogasApp.Layout.Output;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;
using Web.Authorization;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class SiteController : Controller
{
    private const double DefaultReceptorRadiusM = 500;
    private const double MaxReceptorRadiusM = 1000;
    private const long MaxDxfBytes = 20 * 1024 * 1024;

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private readonly ISiteAssessmentService _sites;
    private readonly IProjectService _projects;
    private readonly IReceptorProvider _receptors;

    public SiteController(
        ISiteAssessmentService sites,
        IProjectService projects,
        IReceptorProvider receptors)
    {
        _sites = sites;
        _projects = projects;
        _receptors = receptors;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        var model = await _sites.GetByProjectAsync(projectId, cancellationToken);

        ViewBag.ProjectId = projectId;
        ViewBag.ProjectName = project.Name;

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        var site = await _sites.GetByProjectAsync(projectId, cancellationToken);
        var dto = site is null
            ? new SiteDto { ProjectId = EpcIdCodec.Encode(projectId) }
            : EpcLayoutEditorMapper.ToSiteDto(site);

        return View(new EpcSiteEditorViewModel
        {
            ProjectId = projectId,
            ProjectKey = EpcIdCodec.Encode(projectId),
            ProjectName = project.Name,
            HasSavedSite = site is not null,
            SiteJson = JsonSerializer.Serialize(dto, WebJson)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSite([FromBody] SiteDto dto, CancellationToken cancellationToken)
    {
        var projectId = dto is null ? 0 : EpcIdCodec.Decode(dto.ProjectId);
        if (projectId == 0) return BadRequest(new { success = false, message = "Project is missing." });

        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        try
        {
            var existing = await _sites.GetByProjectAsync(projectId, cancellationToken);
            var name = existing?.Name ?? $"{project.Name} Site";

            var assessment = EpcLayoutEditorMapper.ToSiteAssessment(dto!, projectId, name);
            var saved = await _sites.SaveAsync(assessment, User.Identity?.Name, cancellationToken);

            return Json(new
            {
                success = true,
                site = EpcLayoutEditorMapper.ToSiteDto(saved),
                errors = Array.Empty<string>()
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> FindReceptors(
        double lat,
        double lon,
        double radius = DefaultReceptorRadiusM,
        CancellationToken cancellationToken = default)
    {
        if (lat is < -90 or > 90 || lon is < -180 or > 180)
            return BadRequest(new { success = false, message = "Location is not valid." });

        radius = Math.Clamp(radius, 50, MaxReceptorRadiusM);

        var list = await _receptors.FindNearbyAsync(lat, lon, radius, cancellationToken);
        return Json(new { success = true, receptors = list });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public IActionResult ImportDxf(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { success = false, message = "Choose a DXF file." });

        if (file.Length > MaxDxfBytes)
            return BadRequest(new { success = false, message = "DXF file is larger than 20 MB." });

        if (!Path.GetExtension(file.FileName).Equals(".dxf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Only .dxf files are supported." });

        using var stream = file.OpenReadStream();
        var result = DxfPlotImporter.ImportBoundary(stream);

        return Json(new
        {
            success = result.Success,
            message = result.Message,
            scaleApplied = result.ScaleApplied,
            latitude = result.Latitude,
            longitude = result.Longitude,
            corners = result.Corners.Select(c => new PointDto { X = c.X, Y = c.Y })
        });
    }
    

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long projectId, CancellationToken cancellationToken)
    {
        var deleted = await _sites.DeleteAsync(projectId, cancellationToken);

        if (deleted)
        {
            TempData["Success"] = "Site deleted.";
        }
        else
        {
            TempData["Error"] = "Site was not found.";
        }

        return RedirectToAction(nameof(Index), new { projectId });
    }

    
}
