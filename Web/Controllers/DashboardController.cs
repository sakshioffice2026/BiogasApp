using System.Diagnostics;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;


namespace Web.Controllers;

public class DashboardController : Controller
{
    private readonly IDashboardRepository _dashboards;

    public DashboardController(IDashboardRepository dashboards)
    {
        _dashboards = dashboards;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? projectId, CancellationToken cancellationToken)
    {
        var overview = await _dashboards.GetOverviewAsync(projectId, cancellationToken);
        return View(overview);
    }

    [HttpGet]
    public async Task<IActionResult> Run(Guid runId, CancellationToken cancellationToken)
    {
        var dashboard = await _dashboards.GetDashboardAsync(runId, cancellationToken);
        if (dashboard == null)
        {
            return NotFound();
        }

        return Json(dashboard);
    }

    private async Task<DashboardEpcSummaryDto> BuildEpcSummaryAsync(CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        var projects = await _projects.GetAllAsync(null, cancellationToken);
        timer.Stop();

        var summary = new DashboardEpcSummaryDto
        {
            EtpProjects = projects.Count(p => p.PlantType == (int)PlantType.Etp),
            StpProjects = projects.Count(p => p.PlantType == (int)PlantType.Stp),
            ZldProjects = projects.Count(p => p.PlantType == (int)PlantType.Zld),
            DatabaseResponseMs = timer.ElapsedMilliseconds
        };

        var proposals = (await _proposals.GetListAsync(null, cancellationToken)).Items;

        var active = proposals
            .Where(p => p.Status == (int)ProposalStatus.Draft
                || p.Status == (int)ProposalStatus.Calculated
                || p.Status == (int)ProposalStatus.Submitted)
            .ToList();

        summary.ActiveProposals = active.Count;
        summary.ProposalsAwaiting = active.Count(p => p.Status == (int)ProposalStatus.Submitted);

        // Totals are never added across currencies: the most used currency is shown.
        var mainCurrency = active
            .GroupBy(p => p.CurrencyCode)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (mainCurrency != null)
        {
            summary.CurrencyCode = mainCurrency.Key;
            summary.ProposalPipelineValue = mainCurrency.Sum(p => p.TotalCost);
        }

        var recentIds = projects.OrderByDescending(p => p.Id).Take(5).Select(p => p.Id).ToHashSet();

        var withStreams = 0;
        var withDesign = 0;
        var withLayoutAndPid = 0;

        // The services share one DbContext per request, so the reads run one after another.
        foreach (var project in projects.OrderByDescending(p => p.Id))
        {
            var streams = await _projects.GetStreamsAsync(project.Id, cancellationToken);
            var drawings = await _drawings.GetByProjectAsync(project.Id, null, cancellationToken);
            var pids = await _pids.GetVersionsAsync(project.Id, cancellationToken);
            var layouts = await _layouts.GetVersionsAsync(project.Id, cancellationToken);
            var latestPid = pids.FirstOrDefault();

            summary.DrawingCount += drawings.Count + pids.Count;

            if (streams.Count > 0) withStreams++;
            if (drawings.Any(d => d.DrawingType == (int)DrawingType.Pfd)) withDesign++;
            if (layouts.Count > 0 && latestPid != null) withLayoutAndPid++;

            if (string.Equals(latestPid?.StatusName, "Draft", StringComparison.OrdinalIgnoreCase))
            {
                summary.DraftPidCount++;
            }

            if (string.Equals(latestPid?.StatusName, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                summary.ApprovedProjects++;
            }

            if (recentIds.Contains(project.Id))
            {
                summary.RecentProjects.Add(new DashboardEpcProjectRowDto
                {
                    ProjectId = project.Id,
                    Name = project.Name,
                    ProjectCode = project.ProjectCode,
                    PlantType = project.PlantType,
                    FlowM3PerDay = streams.Sum(s => s.FlowM3PerDay)
                });
            }
        }

        DashboardStageDto Stage(string name, int done) =>
            new() { Name = name, CompletedCount = done, TotalCount = projects.Count };

        summary.WorkflowStages = new List<DashboardStageDto>
        {
            Stage("Enquiry & Design Basis", withStreams),
            Stage("Process Design & PFD", withDesign),
            Stage("Site Layout & P&ID", withLayoutAndPid),
            Stage("P&ID Approval", summary.ApprovedProjects)
        };

        return summary;
    }
}