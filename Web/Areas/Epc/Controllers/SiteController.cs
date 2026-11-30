using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class SiteController : Controller
{
    private readonly ISiteAssessmentService _sites;
    private readonly IProjectService _projects;

    public SiteController(ISiteAssessmentService sites, IProjectService projects)
    {
        _sites = sites;
        _projects = projects;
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

        var model = await _sites.GetByProjectAsync(projectId, cancellationToken)
            ?? new SiteAssessmentDto
            {
                ProjectId = projectId,
                Name = $"{project.Name} Site"
            };

        ViewBag.ProjectName = project.Name;
        LoadLookups();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SiteAssessmentDto model, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(model.ProjectId, cancellationToken);
        if (project is null) return NotFound();

        var displayOnlyKeys = ModelState.Keys
            .Where(k => k.EndsWith(nameof(SiteReceptorDto.ReceptorTypeName))
                        || k.EndsWith(nameof(SiteNoBuildZoneDto.ReasonName)))
            .ToList();

        foreach (var key in displayOnlyKeys)
        {
            ModelState.Remove(key);
        }

        if (ModelState.IsValid)
        {
            try
            {
                await _sites.SaveAsync(model, User.Identity?.Name, cancellationToken);
                TempData["Success"] = "Site saved.";
                return RedirectToAction(nameof(Index), new { projectId = model.ProjectId });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        ViewBag.ProjectName = project.Name;
        LoadLookups();

        return View(model);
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

    private void LoadLookups()
    {
        ViewBag.ReceptorTypes = ToSelectList<EpcReceptorType>();
        ViewBag.NoBuildReasons = ToSelectList<EpcNoBuildReason>();
    }

    private static List<SelectListItem> ToSelectList<TEnum>() where TEnum : struct, Enum
        => Enum.GetValues<TEnum>()
            .Select(v => new SelectListItem(v.ToString(), Convert.ToInt32(v).ToString()))
            .ToList();
}
