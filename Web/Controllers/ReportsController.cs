
using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic;
using Web.Authorization;

namespace Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IProjectRepository _biogasProjects;
    private readonly ISimulationRepository _simulations;
    private readonly IProjectService _epcProjects;
    private readonly IProposalService _proposals;
    private readonly IPidService _pids;

    public ReportsController(
        IProjectRepository biogasProjects,
        ISimulationRepository simulations,
        IProjectService epcProjects,
        IProposalService proposals,
        IPidService pids)
    {
        _biogasProjects = biogasProjects;
        _simulations = simulations;
        _epcProjects = epcProjects;
        _proposals = proposals;
        _pids = pids;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? plantType,
        CancellationToken cancellationToken)
    {
        var model = new ReportsIndexVm
        {
            GeneratedAt = DateTimeOffset.Now,
            SelectedPlantType = plantType
        };

        var hasBiogas = User.HasModule(AppModule.Biogas);
        var hasEpc = User.HasModule(AppModule.Epc);

        // ---------------- BIogas projects ----------------
        var biogasIndex = await _biogasProjects.GetIndexAsync(
            null, null, cancellationToken);

        foreach (var item in biogasIndex.Projects.Where(_ => hasBiogas && (plantType is null or 0)).OrderByDescending(x => x.CreatedAt))
        {
            var project = await _biogasProjects.GetByIdAsync(
                item.Id, cancellationToken);

            if (project == null)
                continue;

            var run = await _simulations.GetLatestRunAsync(
                project.Id, cancellationToken);

            var result = run == null
                ? null
                : await _simulations.GetResultDtoAsync(run.Id, cancellationToken);

            var mix = await _biogasProjects.GetFeedstockMixAsync(
                project.Id, cancellationToken);

            model.Projects.Add(new ReportProjectRow
            {
                System = "Biogas",
                ProjectId = project.Id.ToString(),
                ProjectName = project.Name,
                ProjectCode = project.Id.ToString("N")[..8].ToUpperInvariant(),
                PlantLabel = "Biogas",
                Location = project.LocationCountry,
                Status = project.Status.ToString(),
                CreatedAt = project.CreatedAt,
                BiogasRunVersion = run?.RunVersion,
                BiogasRunCreatedAt = run?.CreatedAt,
                FeedstockCount = mix.Count,
                FeedstockTpd = mix.Sum(x => x.DailyTonnageTpd),
                RawBiogasNm3Day = result?.DigesterKinetics.RawBiogasNm3Day ?? 0,
                CbgKgDay = result?.Upgrading.CbgKgDay ?? 0,
                CbgNm3Day = result?.Upgrading.CbgNm3Day ?? 0,
                BiogasResult = result
            });
        }

        // ---------------- EPC projects ----------------
        var epcProjects = await _epcProjects.GetAllAsync(
            plantType, cancellationToken);

        foreach (var project in epcProjects.Where(_ => hasEpc && plantType != 0).OrderByDescending(x => x.Id))
        {
            var streams = await _epcProjects.GetStreamsAsync(
                project.Id, cancellationToken);

            var proposals = await _proposals.GetByProjectAsync(
                project.Id, cancellationToken);

            var pidVersions = await _pids.GetVersionsAsync(
                project.Id, cancellationToken);

            var latestPid = pidVersions.FirstOrDefault();

            model.Projects.Add(new ReportProjectRow
            {
                System = "EPC",
                ProjectId = project.Id.ToString(),
                ProjectName = project.Name,
                ProjectCode = project.ProjectCode,
                PlantLabel = PlantLabel(project.PlantType),
                Location = project.SiteLocation ?? "",
                ClientName = project.ClientName,
                Status = "EPC",
                StreamCount = streams.Count,
                FlowM3PerDay = streams.Sum(x => x.FlowM3PerDay),
                ProposalCount = proposals.Count,
                ProposalTotal = proposals.Sum(x => x.TotalCost),
                ProposalCurrency = proposals.FirstOrDefault()?.CurrencyCode ?? "INR",
                PidRevisionCount = pidVersions.Count,
                LatestDrawingNo = latestPid?.DrawingNo,
                LatestRevision = latestPid == null
                    ? null
                    : $"R{latestPid.RevisionNo}",
                LatestPidStatus = latestPid?.StatusName,
                PidNodeCount = latestPid?.NodeCount ?? 0,
                PidLineCount = latestPid?.LineCount ?? 0,
                EpcStreams = streams.Select(x => new ReportEpcStream
                {
                    Name = x.StreamName,
                    Flow = x.FlowM3PerDay,
                    Cod = x.CodMgL,
                    Bod = x.BodMgL,
                    Tss = x.TssMgL,
                    Tds = x.TdsMgL,
                    OilGrease = x.OilGreaseMgL,
                    Ph = x.Ph,
                    Temperature = x.TemperatureC
                }).ToList(),
                EpcProposals = proposals.Select(x => new ReportProposal
                {
                    ProposalNo = x.ProposalNo,
                    Version = x.VersionNo,
                    Status = x.StatusName,
                    Currency = x.CurrencyCode,
                    TotalCost = x.TotalCost,
                    CreatedAt = x.CreatedAt,
                    Notes = x.Notes
                }).ToList(),
                EpcPidVersions = pidVersions.Select(x => new ReportPid
                {
                    DrawingNo = x.DrawingNo,
                    Title = x.Title,
                    Revision = x.RevisionNo,
                    Status = x.StatusName,
                    NodeCount = x.NodeCount,
                    LineCount = x.LineCount,
                    ValveCount = x.ValveCount,
                    InstrumentCount = x.InstrumentCount,
                    CreatedAt = x.CreatedAt,
                    ApprovedBy = x.ApprovedBy,
                    ApprovedAt = x.ApprovedAt
                }).ToList()
            });
        }

        // Biogas first, then EPC.
        model.Projects = model.Projects
            .OrderBy(x => x.System == "Biogas" ? 0 : 1)
            .ThenBy(x => x.ProjectName)
            .ToList();

        model.TotalProjects = model.Projects.Count;
        model.TotalBiogasProjects = model.Projects.Count(x => x.System == "Biogas");
        model.TotalEpcProjects = model.Projects.Count(x => x.System == "EPC");

        var epcRows = model.Projects.Where(x => x.System == "EPC").ToList();
        model.TotalStreams = epcRows.Sum(x => x.StreamCount);
        model.TotalFlowM3PerDay = epcRows.Sum(x => x.FlowM3PerDay);
        model.TotalProposals = epcRows.Sum(x => x.ProposalCount);
        model.TotalPidRevisions = epcRows.Sum(x => x.PidRevisionCount);

        return View(model);
    }

    // One project only. system distinguishes GUID Biogas from numeric EPC.
    [HttpGet]
    public async Task<IActionResult> Print(
        string system,
        string projectId,
        CancellationToken cancellationToken)
    {
        if (string.Equals(system, "Biogas", StringComparison.OrdinalIgnoreCase))
        {
            if (!User.HasModule(AppModule.Biogas))
                return Forbid();
            if (!Guid.TryParse(projectId, out var biogasId))
                return NotFound();

            var project = await _biogasProjects.GetByIdAsync(
                biogasId, cancellationToken);

            if (project == null)
                return NotFound();

            var run = await _simulations.GetLatestRunAsync(
                biogasId, cancellationToken);

            var result = run == null
                ? null
                : await _simulations.GetResultDtoAsync(
                    run.Id, cancellationToken);

            var mix = await _biogasProjects.GetFeedstockMixAsync(
                biogasId, cancellationToken);

            var vm = new ProjectPrintVm
            {
                System = "Biogas",
                ProjectId = project.Id.ToString(),
                ProjectName = project.Name,
                ProjectCode = project.Id.ToString("N")[..8].ToUpperInvariant(),
                PlantLabel = "Biogas",
                Location = project.LocationCountry,
                Status = project.Status.ToString(),
                CreatedAt = project.CreatedAt,
                RegulatoryStandard = project.RegulatoryStandard.ToString(),
                DigesterRegime = project.DigesterRegime.ToString(),
                UpgradingTechnology = project.UpgradingTech.ToString(),
                AmbientMin = project.AmbientTempMinC,
                AmbientMax = project.AmbientTempMaxC,
                Feedstocks = mix.Select(x => new ReportFeedstock
                {
                    Name = x.Feedstock?.Name ?? "Feedstock",
                    DailyTonnage = x.DailyTonnageTpd,
                    AvailabilityDays = x.SeasonalAvailabilityDays,
                    TsOverride = x.CustomTsOverride,
                    VsOverride = x.CustomVsOverride,
                    Ts = x.Feedstock?.TsPercent ?? 0,
                    Vs = x.Feedstock?.VsPercentOfTs ?? 0,
                    CnRatio = x.Feedstock?.CnRatio ?? 0,
                    Bmp = x.Feedstock?.BmpNm3PerKgVs ?? 0
                }).ToList(),
                BiogasResult = result,
                BiogasRunVersion = run?.RunVersion,
                BiogasRunCreatedAt = run?.CreatedAt
            };

            ViewData["GeneratedAt"] = DateTimeOffset.Now;
            return View("Print", vm);
        }

        if (string.Equals(system, "EPC", StringComparison.OrdinalIgnoreCase))
        {
            if (!User.HasModule(AppModule.Biogas))
                return Forbid();
            if (!long.TryParse(projectId, out var epcId))
                return NotFound();

            var project = await _epcProjects.GetByIdAsync(
                epcId, cancellationToken);

            if (project == null)
                return NotFound();

            var streams = await _epcProjects.GetStreamsAsync(
                epcId, cancellationToken);

            var proposals = await _proposals.GetByProjectAsync(
                epcId, cancellationToken);

            var pidVersions = await _pids.GetVersionsAsync(
                epcId, cancellationToken);

            var vm = new ProjectPrintVm
            {
                System = "EPC",
                ProjectId = project.Id.ToString(),
                ProjectName = project.Name,
                ProjectCode = project.ProjectCode,
                PlantLabel = PlantLabel(project.PlantType),
                ClientName = project.ClientName,
                Location = project.SiteLocation ?? "",
                Remarks = project.Remarks,
                EpcStreams = streams.Select(x => new ReportEpcStream
                {
                    Name = x.StreamName,
                    Flow = x.FlowM3PerDay,
                    Cod = x.CodMgL,
                    Bod = x.BodMgL,
                    Tss = x.TssMgL,
                    Tds = x.TdsMgL,
                    OilGrease = x.OilGreaseMgL,
                    Ph = x.Ph,
                    Temperature = x.TemperatureC
                }).ToList(),
                EpcProposals = proposals.Select(x => new ReportProposal
                {
                    ProposalNo = x.ProposalNo,
                    Version = x.VersionNo,
                    Status = x.StatusName,
                    Currency = x.CurrencyCode,
                    TotalCost = x.TotalCost,
                    CreatedAt = x.CreatedAt,
                    Notes = x.Notes
                }).ToList(),
                EpcPidVersions = pidVersions.Select(x => new ReportPid
                {
                    DrawingNo = x.DrawingNo,
                    Title = x.Title,
                    Revision = x.RevisionNo,
                    Status = x.StatusName,
                    NodeCount = x.NodeCount,
                    LineCount = x.LineCount,
                    ValveCount = x.ValveCount,
                    InstrumentCount = x.InstrumentCount,
                    CreatedAt = x.CreatedAt,
                    ApprovedBy = x.ApprovedBy,
                    ApprovedAt = x.ApprovedAt
                }).ToList()
            };

            ViewData["GeneratedAt"] = DateTimeOffset.Now;
            return View("Print", vm);
        }

        return NotFound();
    }

    private static string PlantLabel(int plantType) => plantType switch
    {
        1 => "ETP",
        2 => "STP",
        3 => "ZLD",
        _ => "EPC"
    };
}

// ---------------- Report View Models ----------------

public sealed class ReportsIndexVm
{
    public DateTimeOffset GeneratedAt { get; set; }
    public int? SelectedPlantType { get; set; }
    public int TotalProjects { get; set; }
    public int TotalBiogasProjects { get; set; }
    public int TotalEpcProjects { get; set; }
    public int TotalStreams { get; set; }
    public decimal TotalFlowM3PerDay { get; set; }
    public int TotalProposals { get; set; }
    public int TotalPidRevisions { get; set; }
    public List<ReportProjectRow> Projects { get; set; } = new();
}

public class ReportProjectRow
{
    public string System { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public string ProjectCode { get; set; } = "";
    public string PlantLabel { get; set; } = "";
    public string Location { get; set; } = "";
    public string? ClientName { get; set; }
    public string Status { get; set; } = "";
    public DateTime? CreatedAt { get; set; }

    public int StreamCount { get; set; }
    public decimal FlowM3PerDay { get; set; }
    public int ProposalCount { get; set; }
    public decimal ProposalTotal { get; set; }
    public string ProposalCurrency { get; set; } = "INR";
    public int PidRevisionCount { get; set; }
    public string? LatestDrawingNo { get; set; }
    public string? LatestRevision { get; set; }
    public string? LatestPidStatus { get; set; }
    public int PidNodeCount { get; set; }
    public int PidLineCount { get; set; }

    public int FeedstockCount { get; set; }
    public decimal FeedstockTpd { get; set; }
    public double RawBiogasNm3Day { get; set; }
    public double CbgKgDay { get; set; }
    public double CbgNm3Day { get; set; }
    public int? BiogasRunVersion { get; set; }
    public DateTime? BiogasRunCreatedAt { get; set; }
    public SimulationResultDto? BiogasResult { get; set; }

    public List<ReportEpcStream> EpcStreams { get; set; } = new();
    public List<ReportProposal> EpcProposals { get; set; } = new();
    public List<ReportPid> EpcPidVersions { get; set; } = new();
}

public sealed class ProjectPrintVm : ReportProjectRow
{
    public string? RegulatoryStandard { get; set; }
    public string? DigesterRegime { get; set; }
    public string? UpgradingTechnology { get; set; }
    public decimal AmbientMin { get; set; }
    public decimal AmbientMax { get; set; }
    public string? Remarks { get; set; }
    public List<ReportFeedstock> Feedstocks { get; set; } = new();
}

public sealed class ReportFeedstock
{
    public string Name { get; set; } = "";
    public decimal DailyTonnage { get; set; }
    public int AvailabilityDays { get; set; }
    public decimal? TsOverride { get; set; }
    public decimal? VsOverride { get; set; }
    public decimal Ts { get; set; }
    public decimal Vs { get; set; }
    public decimal CnRatio { get; set; }
    public decimal Bmp { get; set; }
}

public sealed class ReportEpcStream
{
    public string Name { get; set; } = "";
    public decimal Flow { get; set; }
    public decimal Cod { get; set; }
    public decimal Bod { get; set; }
    public decimal Tss { get; set; }
    public decimal Tds { get; set; }
    public decimal OilGrease { get; set; }
    public decimal Ph { get; set; }
    public decimal Temperature { get; set; }
}

public sealed class ReportProposal
{
    public string ProposalNo { get; set; } = "";
    public int Version { get; set; }
    public string Status { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal TotalCost { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Notes { get; set; }
}

public sealed class ReportPid
{
    public string DrawingNo { get; set; } = "";
    public string Title { get; set; } = "";
    public int Revision { get; set; }
    public string Status { get; set; } = "";
    public int NodeCount { get; set; }
    public int LineCount { get; set; }
    public int ValveCount { get; set; }
    public int InstrumentCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
   
}

public class ReportEquipment
{
    public string Tag { get; set; } = "";
    public string Type { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
}
