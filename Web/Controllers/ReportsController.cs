
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IProjectService _projects;
    private readonly IProposalService _proposals;
    private readonly IPidService _pids;

    public ReportsController(
        IProjectService projects,
        IProposalService proposals,
        IPidService pids)
    {
        _projects = projects;
        _proposals = proposals;
        _pids = pids;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? plantType,
        CancellationToken cancellationToken)
    {
        var projects = await _projects.GetAllAsync(plantType, cancellationToken);
        var model = new ReportsIndexViewModel
        {
            SelectedPlantType = plantType,
            GeneratedAt = DateTimeOffset.Now
        };

        // Service implementations share the request DbContext; keep reads sequential.
        foreach (var project in projects.OrderByDescending(x => x.Id))
        {
            var streams = await _projects.GetStreamsAsync(
                project.Id, cancellationToken);

            var proposals = await _proposals.GetByProjectAsync(
                project.Id, cancellationToken);

            var pidVersions = await _pids.GetVersionsAsync(
                project.Id, cancellationToken);

            var latestPid = pidVersions.FirstOrDefault();

            model.Projects.Add(new ProjectReportRow
            {
                ProjectId = project.Id,
                ProjectCode = project.ProjectCode,
                ProjectName = project.Name,
                ClientName = project.ClientName,
                SiteLocation = project.SiteLocation,
                PlantType = project.PlantType,
                PlantTypeName = Enum.IsDefined(typeof(PlantType), project.PlantType)
                    ? ((PlantType)project.PlantType).ToString().ToUpperInvariant()
                    : "OTHER",
                StreamCount = streams.Count,
                DesignFlowM3PerDay = streams.Sum(x => x.FlowM3PerDay),
                ProposalCount = proposals.Count,
                PidRevisionCount = pidVersions.Count,
                LatestDrawingNo = latestPid?.DrawingNo,
                LatestRevision = latestPid is null
                    ? null
                    : $"R{latestPid.RevisionNo}",
                LatestPidStatus = latestPid?.StatusName,
                PidNodeCount = latestPid?.NodeCount ?? 0,
                PidLineCount = latestPid?.LineCount ?? 0
            });
        }

        model.TotalProjects = model.Projects.Count;
        model.TotalStreams = model.Projects.Sum(x => x.StreamCount);
        model.TotalProposals = model.Projects.Sum(x => x.ProposalCount);
        model.TotalDesignFlowM3PerDay =
            model.Projects.Sum(x => x.DesignFlowM3PerDay);
        model.TotalPidRevisions = model.Projects.Sum(x => x.PidRevisionCount);

        return View(model);
    }
}

public sealed class ReportsIndexViewModel
{
    public int? SelectedPlantType { get; set; }

    public DateTimeOffset GeneratedAt { get; set; }

    public int TotalProjects { get; set; }

    public int TotalStreams { get; set; }

    public int TotalProposals { get; set; }

    public int TotalPidRevisions { get; set; }

    public decimal TotalDesignFlowM3PerDay { get; set; }

    public List<ProjectReportRow> Projects { get; } = new();
}

public sealed class ProjectReportRow
{
    public long ProjectId { get; set; }

    public string ProjectCode { get; set; } = string.Empty;

    public string ProjectName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string? SiteLocation { get; set; }

    public int PlantType { get; set; }

    public string PlantTypeName { get; set; } = string.Empty;

    public int StreamCount { get; set; }

    public decimal DesignFlowM3PerDay { get; set; }

    public int ProposalCount { get; set; }

    public int PidRevisionCount { get; set; }

    public string? LatestDrawingNo { get; set; }

    public string? LatestRevision { get; set; }

    public string? LatestPidStatus { get; set; }

    public int PidNodeCount { get; set; }

    public int PidLineCount { get; set; }
}
