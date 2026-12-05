using BiogasApp.Epc.Business;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;
using Web.Authorization;

namespace Web.Areas.Epc.Controllers;

public class EpcHazopDeleteRowRequest
{
    public Guid Id { get; set; }
}

public class EpcHazopRevisionRequest
{
    public Guid Id { get; set; }
}

[Area("Epc")]
[Authorize]
public sealed class HazopController : Controller
{
    private const string XlsxMime =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly JsonSerializerOptions HazopJson = CreateJson();

    private readonly IEpcHazopService _hazop;

    public HazopController(IEpcHazopService hazop)
    {
        _hazop = hazop;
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
            return await JsonSerializer.DeserializeAsync<T>(
                Request.Body, HazopJson, cancellationToken);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string FileName(HazopStudyDto study, string extension) =>
        $"{study.DrawingNo}_Rev{study.PidRevisionNo}_HAZOP_Rev{study.StudyRevisionNo}.{extension}";

    [HttpGet]
    public async Task<IActionResult> Index(
        long pidDiagramId, CancellationToken cancellationToken)
    {
        if (pidDiagramId <= 0) return BadRequest();

        var model = await _hazop.GetIndexAsync(
            EpcIdCodec.Encode(pidDiagramId), cancellationToken);
        if (model is null) return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(
        long pidDiagramId, CancellationToken cancellationToken)
    {
        if (pidDiagramId <= 0) return BadRequest();

        var result = await _hazop.GenerateAsync(
            EpcIdCodec.Encode(pidDiagramId),
            User.Identity?.Name,
            cancellationToken);

        if (!result.Success || !result.StudyId.HasValue)
        {
            TempData["HazopError"] =
                result.Error ?? "Unable to generate the HAZOP study.";
            return RedirectToAction(nameof(Index), new { pidDiagramId });
        }

        return RedirectToAction(nameof(Study), new { id = result.StudyId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Study(
        Guid id, Guid? nodeId, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return BadRequest();

        var model = await _hazop.GetStudyViewAsync(id, nodeId, cancellationToken);
        if (model is null) return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRow(CancellationToken cancellationToken)
    {
        var req = await ReadBodyAsync<HazopRowSaveRequest>(cancellationToken);
        if (req is null || req.DeviationId == Guid.Empty)
        {
            return BadRequest("Invalid row.");
        }

        try
        {
            var saved = await _hazop.SaveRowAsync(
                req, User.Identity?.Name, cancellationToken);
            return saved is null ? NotFound() : Json(saved, HazopJson);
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
        if (req is null || req.HazopNodeId == Guid.Empty)
        {
            return BadRequest("Invalid row.");
        }

        try
        {
            var added = await _hazop.AddRowAsync(
                req, User.Identity?.Name, cancellationToken);
            return added is null ? NotFound() : Json(added, HazopJson);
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
        var req = await ReadBodyAsync<EpcHazopDeleteRowRequest>(cancellationToken);
        if (req is null || req.Id == Guid.Empty)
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
        if (req is null || req.StudyId == Guid.Empty)
        {
            return BadRequest("Invalid request.");
        }

        try
        {
            var ok = await _hazop.SetStatusAsync(
                req, User.Identity?.Name, cancellationToken);
            return ok
                ? Json(new { ok = true, status = req.Status.ToString() })
                : NotFound();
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
        var req = await ReadBodyAsync<EpcHazopRevisionRequest>(cancellationToken);
        if (req is null || req.Id == Guid.Empty)
        {
            return BadRequest("Invalid request.");
        }

        try
        {
            var newId = await _hazop.CreateRevisionAsync(
                req.Id, User.Identity?.Name, cancellationToken);
            return newId.HasValue
                ? Json(new { ok = true, id = newId.Value })
                : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudy(
        Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return BadRequest();

        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study is null) return NotFound();

        var pidDiagramId = EpcIdCodec.Decode(study.PidDiagramId);

        try
        {
            await _hazop.DeleteStudyAsync(id, cancellationToken);
            TempData["HazopSuccess"] = "HAZOP study deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["HazopError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { pidDiagramId });
    }

    [HttpGet]
    [RequiresView]
    public async Task<IActionResult> ExportExcel(
        Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return BadRequest();

        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study is null) return NotFound();

        var bytes = await _hazop.ExportExcelAsync(id, cancellationToken);
        return bytes is null
            ? NotFound()
            : File(bytes, XlsxMime, FileName(study, "xlsx"));
    }

    [HttpGet]
    [RequiresView]
    public async Task<IActionResult> ExportPdf(
        Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return BadRequest();

        var study = await _hazop.GetStudyAsync(id, cancellationToken);
        if (study is null) return NotFound();

        var bytes = await _hazop.ExportPdfAsync(id, cancellationToken);
        return bytes is null
            ? NotFound()
            : File(bytes, "application/pdf", FileName(study, "pdf"));
    }
}               