using BiogasApp.Database.Enums;
using BiogasApp.Epc.Business;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
using BiogasApp.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;
using Web.Authorization;


namespace Web.Areas.Epc.Controllers;

[Area("Epc")]
[Authorize]
public class PidController : Controller
{

    private readonly IPidService _pids;
    private readonly IProjectService _projects;
    private static readonly JsonSerializerOptions PidJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };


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

    [HttpGet]
    public async Task<IActionResult> Editor(long pidDiagramId, CancellationToken cancellationToken)
    {
        var dto = await _pids.GetAsync(pidDiagramId, cancellationToken);
        if (dto is null) return NotFound();

        var projectId = EpcIdCodec.Decode(dto.ProjectId);
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return NotFound();

        var revisions = await _pids.GetRevisionsAsync(pidDiagramId, cancellationToken);

        var model = new EpcPidEditorViewModel
        {
            ProjectId = projectId,
            ProjectName = project.Name,
            PidDiagramId = pidDiagramId,
            DiagramKey = dto.Id,
            DrawingNo = dto.DrawingNo,
            Title = dto.Title,
            RevisionNo = dto.RevisionNo,
            StatusName = dto.Status.ToString(),
            IsReadOnly = dto.Status == PidApprovalStatus.Approved || dto.Status == PidApprovalStatus.Superseded,
            Revisions = revisions.ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Data(Guid id, CancellationToken cancellationToken)
    {
        var diagramId = EpcIdCodec.Decode(id);
        if (diagramId == 0) return NotFound();

        var dto = await _pids.GetAsync(diagramId, cancellationToken);
        if (dto is null) return NotFound();

        return Json(dto, PidJson);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CancellationToken cancellationToken)
    {
        var dto = await ReadBodyAsync<PidDiagramDto>(cancellationToken);
        if (dto is null || dto.Id == Guid.Empty) return BadRequest("Invalid diagram.");

        try
        {
            var saved = await _pids.SaveAsync(dto, User.Identity?.Name, cancellationToken);
            return saved is null ? NotFound() : Json(saved, PidJson);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(CancellationToken cancellationToken)
    {
        var request = await ReadBodyAsync<EpcPidStatusRequest>(cancellationToken);
        if (request is null || request.Id == Guid.Empty) return BadRequest("Invalid request.");

        var diagramId = EpcIdCodec.Decode(request.Id);
        if (diagramId == 0) return NotFound();

        try
        {
            var ok = await _pids.ChangeStatusAsync(
                diagramId, (byte)request.Status, User.Identity?.Name, request.Remarks, cancellationToken);

            return ok ? Json(new { ok = true, status = request.Status.ToString() }) : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewRevision(CancellationToken cancellationToken)
    {
        var request = await ReadBodyAsync<EpcPidRevisionRequest>(cancellationToken);
        if (request is null || request.Id == Guid.Empty) return BadRequest("Invalid request.");

        var diagramId = EpcIdCodec.Decode(request.Id);
        if (diagramId == 0) return NotFound();

        var ok = await _pids.CreateRevisionAsync(diagramId, User.Identity?.Name, request.Remarks, cancellationToken);

        return ok ? Json(new { ok = true }) : NotFound();
    }

    private async Task<T?> ReadBodyAsync<T>(CancellationToken cancellationToken)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(Request.Body, PidJson, cancellationToken);
        }
        catch (JsonException)
        {
            return default;
        }
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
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
    [RequiresView]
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

    public class EpcPidStatusRequest
    {
        public Guid Id { get; set; }

        public PidApprovalStatus Status { get; set; }

        public string? Remarks { get; set; }
    }

    public class EpcPidRevisionRequest
    {
        public Guid Id { get; set; }

        public string? Remarks { get; set; }
    }
}
