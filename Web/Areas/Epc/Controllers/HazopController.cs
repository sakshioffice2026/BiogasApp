using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Authorization;

namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public sealed class HazopController : Controller
{
    private readonly IEpcHazopService _hazop;

    public HazopController(IEpcHazopService hazop)
    {
        _hazop = hazop;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long pidDiagramId, CancellationToken cancellationToken)
    {
        if (pidDiagramId <= 0) return BadRequest();

        var studies = await _hazop.GetIndexAsync(pidDiagramId, cancellationToken);
        ViewBag.PidDiagramId = pidDiagramId;

        return View(studies);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(long pidDiagramId, CancellationToken cancellationToken)
    {
        if (pidDiagramId <= 0) return BadRequest();

        var result = await _hazop.GenerateAsync(
            pidDiagramId, User.Identity?.Name, cancellationToken);

        if (!result.Success || !result.StudyId.HasValue)
        {
            TempData["Error"] = result.Error ?? "Unable to generate the HAZOP study.";
            return RedirectToAction(nameof(Index), new { pidDiagramId });
        }

        TempData["Success"] = "HAZOP study generated.";
        return RedirectToAction(nameof(Study), new { studyId = result.StudyId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Study(long studyId, CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var study = await _hazop.GetStudyAsync(studyId, cancellationToken);
        if (study is null) return NotFound();

        return View(study);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDeviation(
        long studyId,
        long deviationId,
        HazopDeviation updatedDeviation,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0 || deviationId <= 0) return BadRequest();

        var saved = await _hazop.SaveDeviationAsync(
            deviationId, updatedDeviation, User.Identity?.Name, cancellationToken);

        if (saved is null) return NotFound();

        TempData["Success"] = "Deviation saved.";
        return RedirectToAction(nameof(Study), new { studyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDeviation(
        long studyId,
        long nodeId,
        HazopDeviation deviation,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0 || nodeId <= 0) return BadRequest();

        var added = await _hazop.AddDeviationAsync(
            nodeId, deviation, User.Identity?.Name, cancellationToken);

        if (added is null) return NotFound();

        TempData["Success"] = "Deviation added.";
        return RedirectToAction(nameof(Study), new { studyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDeviation(
        long studyId,
        long deviationId,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0 || deviationId <= 0) return BadRequest();

        var deleted = await _hazop.DeleteDeviationAsync(deviationId, cancellationToken);
        if (!deleted) return NotFound();

        TempData["Success"] = "Deviation deleted.";
        return RedirectToAction(nameof(Study), new { studyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(
        long studyId,
        byte status,
        string? remarks,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var updated = await _hazop.SetStatusAsync(
            studyId, status, remarks, User.Identity?.Name, cancellationToken);

        if (!updated) return NotFound();

        TempData["Success"] = "HAZOP study status updated.";
        return RedirectToAction(nameof(Study), new { studyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRevision(
        long studyId,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var revisionStudyId = await _hazop.CreateRevisionAsync(
            studyId, User.Identity?.Name, cancellationToken);

        if (!revisionStudyId.HasValue) return NotFound();

        TempData["Success"] = "HAZOP revision created.";
        return RedirectToAction(nameof(Study), new { studyId = revisionStudyId.Value });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudy(
        long studyId,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var deleted = await _hazop.DeleteStudyAsync(studyId, cancellationToken);
        if (!deleted) return NotFound();

        TempData["Success"] = "HAZOP study deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> ExportExcel(
        long studyId,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var content = await _hazop.ExportExcelAsync(studyId, cancellationToken);
        if (content is null) return NotFound();

        return File(content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"EPC-HAZOP-{studyId}.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> ExportPdf(
        long studyId,
        CancellationToken cancellationToken)
    {
        if (studyId <= 0) return BadRequest();

        var content = await _hazop.ExportPdfAsync(studyId, cancellationToken);
        if (content is null) return NotFound();

        return File(content, "application/pdf", $"EPC-HAZOP-{studyId}.pdf");
    }
}
