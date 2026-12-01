
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize]
public sealed class OperationsController : Controller
{
    private readonly IProjectService _projects;
    private readonly IProposalService _proposals;
    private readonly IPidService _pids;

    public OperationsController(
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
        var allProjects = await _projects.GetAllAsync(null, cancellationToken);

        var projects = plantType.HasValue
            ? allProjects.Where(x => x.PlantType == plantType.Value).ToList()
            : allProjects.ToList();

        var model = new OperationsViewModel
        {
            SelectedPlantType = plantType,
            TotalProjects = projects.Count
        };

        foreach (var project in projects.OrderByDescending(x => x.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var streams = await _projects.GetStreamsAsync(
                project.Id,
                cancellationToken);

            var proposals = await _proposals.GetByProjectAsync(
                project.Id,
                cancellationToken);

            var versions = await _pids.GetVersionsAsync(
                project.Id,
                cancellationToken);

            var latestPid = versions
                .OrderByDescending(x => x.RevisionNo)
                .FirstOrDefault();

            var flow = streams.Sum(x => x.FlowM3PerDay);

            model.TotalDesignFlowM3PerDay += flow;
            model.ProjectsWithStreams += streams.Count > 0 ? 1 : 0;
            model.ActiveProposals += proposals.Count;

            if (latestPid is not null)
            {
                model.ProjectsWithPid++;

                if (string.Equals(
                    latestPid.StatusName,
                    "Approved",
                    StringComparison.OrdinalIgnoreCase))
                {
                    model.ApprovedPids++;
                }
                else if (string.Equals(
                    latestPid.StatusName,
                    "Draft",
                    StringComparison.OrdinalIgnoreCase)
                    || string.Equals(
                    latestPid.StatusName,
                    "In Review",
                    StringComparison.OrdinalIgnoreCase))
                {
                    model.PidsAwaitingAction++;
                }
            }

            model.Projects.Add(new OperationsProjectRow
            {
                ProjectId = project.Id,
                ProjectCode = project.ProjectCode,
                ProjectName = project.Name,
                ClientName = project.ClientName,
                PlantType = PlantLabel(project.PlantType),
                Location = project.SiteLocation,
                DesignFlowM3PerDay = flow,
                StreamCount = streams.Count,
                ProposalCount = proposals.Count,
                DrawingNo = latestPid?.DrawingNo,
                RevisionNo = latestPid?.RevisionNo,
                PidStatus = latestPid?.StatusName ?? "Not generated"
            });
        }

        model.Projects = model.Projects
            .OrderBy(x => x.ProjectCode)
            .ToList();

        return View(model);
    }

    private static string PlantLabel(int plantType) => plantType switch
    {
        1 => "ETP",
        2 => "STP",
        3 => "ZLD",
        _ => "EPC"
    };
}

public sealed class OperationsViewModel
{
    public int? SelectedPlantType { get; set; }

    public int TotalProjects { get; set; }

    public int ProjectsWithStreams { get; set; }

    public int ProjectsWithPid { get; set; }

    public int ApprovedPids { get; set; }

    public int PidsAwaitingAction { get; set; }

    public int ActiveProposals { get; set; }

    public decimal TotalDesignFlowM3PerDay { get; set; }

    public List<OperationsProjectRow> Projects { get; set; } = new();
}

public sealed class OperationsProjectRow
{
    public long ProjectId { get; set; }

    public string ProjectCode { get; set; } = string.Empty;

    public string ProjectName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string PlantType { get; set; } = string.Empty;

    public string? Location { get; set; }

    public decimal DesignFlowM3PerDay { get; set; }

    public int StreamCount { get; set; }

    public int ProposalCount { get; set; }

    public string? DrawingNo { get; set; }

    public int? RevisionNo { get; set; }

    public string PidStatus { get; set; } = string.Empty;
}
