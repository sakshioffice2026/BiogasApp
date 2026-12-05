using BiogasApp.Business.Hazop;
using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Web.Controllers;

public class HazopDeleteRowRequest
{
    public Guid Id { get; set; }
}

public class HazopRevisionRequest
{
    public Guid Id { get; set; }
}

public class HazopController : Controller
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly JsonSerializerOptions HazopJson = CreateJson();

    private readonly IHazopRepository _hazop;
    private readonly IHazopExport _export;
    private readonly HazopNodeBuilder _nodeBuilder;
    private readonly HazopDeviationGenerator _generator;

    public HazopController(
        IHazopRepository hazop,
        IHazopExport export,
        HazopNodeBuilder nodeBuilder,
        HazopDeviationGenerator generator)
    {
        _hazop = hazop;
        _export = export;
        _nodeBuilder = nodeBuilder;
        _generator = generator;
    }

    private static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private async Task<T?> ReadBodyAsync<T>(CancellationToken cancellationToken)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(Request.Body, HazopJson, cancellationToken);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string FileName(HazopStudyDto study, string extension) =>
        $"{study.DrawingNo}_Rev{study.PidRevisionNo}_HAZOP_Rev{study.StudyRevisionNo}.{extension}";

    // ------------------------------------------------------------------ list

    [HttpGet]
    public async Task<IActionResult> Index(Guid id, CancellationToken cancellationToken)
    {
        var model = await _hazop.GetIndexAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    // ------------------------------------------------------------------ generate

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(Guid pidDiagramId, CancellationToken cancellationToken)
    {
        var diagram = await _hazop.GetDiagramForGenerationAsync(pidDiagramId, cancellationToken);
        if (diagram == null)
        {
            return NotFound();
        }

        var rules = await _hazop.GetActiveRulesAsync(cancellationToken);
        if (rules.Count == 0)
        {
            TempData["HazopError"] = "No active HAZOP rules found. Add rules first.";
            return RedirectToAction(nameof(Index), new { id = pidDiagramId });
        }

        var nodes = _nodeBuilder.Build(diagram);
        if (nodes.Count == 0)
        {
            TempData["HazopError"] = "This P&ID has no equipment to study.";
            return RedirectToAction(nameof(Index), new { id = pidDiagramId });
        }

        var user = User?.Identity?.Name;
        _generator.Generate(diagram, nodes, rules, user);

        var index = await _hazop.GetIndexAsync(pidDiagramId, cancellationToken);
        var nextRevision = index == null || index.Studies.Count == 0
            ? 1
            : index.Studies.Max(s => s.StudyRevisionNo) + 1;

        var pidRevisionId = diagram.Revisions
            .Where(r => r.RevisionNo == diagram.RevisionNo)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefault();

        var study = new HazopStudy
        {
            Id = Guid.NewGuid(),
            PidDiagramId = pidDiagramId,
            PidRevisionId = pidRevisionId,
            PidRevisionNo = diagram.RevisionNo,
            StudyRevisionNo = nextRevision,
            Title = $"HAZOP - {diagram.DrawingNo} Rev {diagram.RevisionNo}",
            Status = HazopStatus.Draft,
            CreatedBy = user,
            CreatedAt = DateTime.UtcNow
        };

        var studyId = await _hazop.CreateStudyAsync(study, cancellationToken);

        foreach (var node in nodes)
        {
            node.HazopStudyId = studyId;
        }

        var saved = await _hazop.ReplaceStudyContentAsync(studyId, nodes, user, cancellationToken);
        if (!saved)
        {
            TempData["HazopError"] = "HAZOP study could not be saved. Try again.";
            return RedirectToAction(nameof(Index), new { id = pidDiagramId });
        }

        return RedirectToAction(nameof(Study), new { id = studyId });
    }

    // ------------------------------------------------------------------ study

    [HttpGet]
    public async Task<IActionResult> Study(Guid id, Guid? nodeId, CancellationToken cancellationToken)
    {
        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study == null)
        {
            return NotFound();
        }

        var index = await _hazop.GetIndexAsync(study.PidDiagramId, cancellationToken);

        Guid? selected = nodeId.HasValue && study.Nodes.Any(n => n.Id == nodeId.Value)
            ? nodeId
            : study.Nodes.OrderBy(n => n.NodeNo).Select(n => (Guid?)n.Id).FirstOrDefault();

        var model = new HazopStudyViewModel
        {
            Study = study,
            SelectedNodeId = selected,
            IsReadOnly = study.Status == HazopStatus.Approved,
            PidRevisionChanged = index != null && index.PidRevisionNo != study.PidRevisionNo
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRow(CancellationToken cancellationToken)
    {
        var req = await ReadBodyAsync<HazopRowSaveRequest>(cancellationToken);
        if (req == null || req.DeviationId == Guid.Empty)
        {
            return BadRequest("Invalid row.");
        }

        try
        {
            var saved = await _hazop.SaveRowAsync(req, User?.Identity?.Name, cancellationToken);
            return saved == null ? NotFound() : Json(saved, HazopJson);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRow(CancellationToken cancellationToken)
    {
        var req = await ReadBodyAsync<HazopAddRowRequest>(cancellationToken);
        if (req == null || req.HazopNodeId == Guid.Empty)
        {
            return BadRequest("Invalid row.");
        }

        try
        {
            var added = await _hazop.AddRowAsync(req, User?.Identity?.Name, cancellationToken);
            return added == null ? NotFound() : Json(added, HazopJson);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRow(CancellationToken cancellationToken)
    {
        var req = await ReadBodyAsync<HazopDeleteRowRequest>(cancellationToken);
        if (req == null || req.Id == Guid.Empty)
        {
            return BadRequest("Invalid row.");
        }

        try
        {
            var ok = await _hazop.DeleteRowAsync(req.Id, cancellationToken);
            return ok ? Json(new { ok = true }) : NotFound();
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
        var req = await ReadBodyAsync<HazopSetStatusRequest>(cancellationToken);
        if (req == null || req.StudyId == Guid.Empty)
        {
            return BadRequest("Invalid request.");
        }

        try
        {
            var ok = await _hazop.SetStatusAsync(req, User?.Identity?.Name, cancellationToken);
            return ok ? Json(new { ok = true, status = req.Status.ToString() }) : NotFound();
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
        var req = await ReadBodyAsync<HazopRevisionRequest>(cancellationToken);
        if (req == null || req.Id == Guid.Empty)
        {
            return BadRequest("Invalid request.");
        }

        try
        {
            var newId = await _hazop.CreateRevisionAsync(req.Id, User?.Identity?.Name, cancellationToken);
            return newId.HasValue ? Json(new { ok = true, id = newId.Value }) : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudy(Guid id, CancellationToken cancellationToken)
    {
        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study == null)
        {
            return NotFound();
        }

        try
        {
            await _hazop.DeleteStudyAsync(id, cancellationToken);
            TempData["HazopSuccess"] = "HAZOP study deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["HazopError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { id = study.PidDiagramId });
    }

    // ------------------------------------------------------------------ export

    [HttpGet]
    public async Task<IActionResult> ExportExcel(Guid id, CancellationToken cancellationToken)
    {
        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study == null)
        {
            return NotFound();
        }

        var bytes = await _export.BuildExcelAsync(id, cancellationToken);
        return bytes == null ? NotFound() : File(bytes, XlsxMime, FileName(study, "xlsx"));
    }

    [HttpGet]
    public async Task<IActionResult> ExportPdf(Guid id, CancellationToken cancellationToken)
    {
        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study == null)
        {
            return NotFound();
        }

        var bytes = await _export.BuildPdfAsync(id, cancellationToken);
        return bytes == null ? NotFound() : File(bytes, "application/pdf", FileName(study, "pdf"));
    }
}
