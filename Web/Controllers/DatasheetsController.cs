using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Authorization;

namespace Web.Controllers;

/// <summary>One project row in the datasheet project picker.</summary>
public sealed record DatasheetProjectRow(string System, string ProjectId, string Name, string Plant);

/// <summary>
/// Common datasheet register and editor for Biogas and EPC projects.
/// The system is passed as "Biogas" or "Epc" and ids stay strings.
/// </summary>
[Authorize]
public class DatasheetsController : Controller
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IDatasheetService _service;
    private readonly ICommonDatasheetExport _export;
    private readonly IProjectRepository _biogasProjects;
    private readonly IProjectService _epcProjects;

    public DatasheetsController(
        IDatasheetService service,
        ICommonDatasheetExport export,
        IProjectRepository biogasProjects,
        IProjectService epcProjects)
    {
        _service = service;
        _export = export;
        _biogasProjects = biogasProjects;
        _epcProjects = epcProjects;
    }

    // ---------- project picker or register ----------

    [HttpGet]
    public async Task<IActionResult> Index(string? system, string? projectId, CancellationToken cancellationToken)
    {
        if (!TryParseSystem(system, out var src) || string.IsNullOrWhiteSpace(projectId))
        {
            var rows = new List<DatasheetProjectRow>();

            if (User.HasModule(AppModule.Biogas))
            {
                var biogas = await _biogasProjects.GetIndexAsync(null, null, cancellationToken);
                rows.AddRange(biogas.Projects.Select(p =>
                    new DatasheetProjectRow("Biogas", p.Id.ToString(), p.Name, "Biogas")));
            }

            if (User.HasModule(AppModule.Epc))
            {
                var epc = await _epcProjects.GetAllAsync(null, cancellationToken);
                rows.AddRange(epc.Select(p =>
                    new DatasheetProjectRow("Epc", p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), p.Name, PlantLabel(p.PlantType))));
            }

            return View("~/Views/Datasheet/Projects.cshtml", rows);
        }

        var workspace = await _service.GetWorkspaceAsync(src, projectId, cancellationToken);
        if (workspace is null)
        {
            return NotFound();
        }

        return View("~/Views/Datasheet/Index.cshtml", workspace);
    }

    // ---------- editor ----------

    [HttpGet]
    public async Task<IActionResult> Editor(string system, string projectId, string equipmentId, CancellationToken cancellationToken)
    {
        if (!TryParseSystem(system, out var src))
        {
            return NotFound();
        }

        var datasheet = await _service.GetDatasheetAsync(src, projectId, equipmentId, cancellationToken);
        if (datasheet is null)
        {
            return NotFound();
        }

        return View("~/Views/Datasheet/Editor.cshtml", datasheet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromForm] SaveCommonDatasheetRequest request, CancellationToken cancellationToken)
    {
        var saved = await _service.SaveAsync(request, User.Identity?.Name, cancellationToken);
        if (saved is null)
        {
            return NotFound();
        }

        TempData["Success"] = $"Datasheet saved as draft (Rev {saved.CurrentRevisionNo}).";
        return RedirectToAction(nameof(Editor), new
        {
            system = request.SourceSystem.ToString(),
            projectId = request.SourceProjectId,
            equipmentId = request.SourceEquipmentId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(
        [FromForm] DecideCommonDatasheetRequest request,
        string system,
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("ClientAdmin");
        if (request.Decision != DatasheetApprovalDecision.Submitted && !isAdmin)
        {
            return Forbid();
        }

        try
        {
            await _service.DecideAsync(request, User.Identity?.Name, cancellationToken);
            TempData["Success"] = request.Decision switch
            {
                DatasheetApprovalDecision.Submitted => "Datasheet submitted for review.",
                DatasheetApprovalDecision.Approved => "Datasheet approved.",
                _ => "Datasheet rejected."
            };
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Editor), new { system, projectId, equipmentId });
    }

    // ---------- exports ----------

    [HttpGet]
    public async Task<IActionResult> ExportExcel(string system, string projectId, string? equipmentId, CancellationToken cancellationToken)
    {
        if (!TryParseSystem(system, out var src))
        {
            return NotFound();
        }

        try
        {
            var bytes = await _export.BuildExcelAsync(src, projectId, equipmentId, cancellationToken);
            return File(bytes, XlsxMime, FileName(equipmentId, "xlsx"));
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { system, projectId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ExportPdf(string system, string projectId, string? equipmentId, CancellationToken cancellationToken)
    {
        if (!TryParseSystem(system, out var src))
        {
            return NotFound();
        }

        try
        {
            var bytes = await _export.BuildPdfAsync(src, projectId, equipmentId, cancellationToken);
            return File(bytes, "application/pdf", FileName(equipmentId, "pdf"));
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { system, projectId });
        }
    }

    // ---------- helpers ----------

    private static bool TryParseSystem(string? value, out DatasheetSourceSystem system)
        => Enum.TryParse(value, ignoreCase: true, out system) && Enum.IsDefined(system);

    private static string FileName(string? equipmentId, string extension)
        => string.IsNullOrWhiteSpace(equipmentId) ? $"Datasheets.{extension}" : $"Datasheet_{equipmentId}.{extension}";

    // EPC stores plant type as an int: 1 = ETP, 2 = STP, 3 = ZLD.
    private static string PlantLabel(int plantType) => plantType switch
    {
        1 => "ETP",
        2 => "STP",
        3 => "ZLD",
        _ => "EPC"
    };
}
