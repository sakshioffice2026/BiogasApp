using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Epc.Controllers;

/// <summary>EPC process plant hub: ETP, STP and ZLD views.</summary>
[Area("Epc")]
[Authorize]
public class HubController : Controller
{
    private readonly IProjectService _projects;
    private readonly IProposalService _proposals;
    private readonly IPidService _pids;
    private readonly ILayoutService _layouts;

    public HubController(
        IProjectService projects,
        IProposalService proposals,
        IPidService pids,
        ILayoutService layouts)
    {
        _projects = projects;
        _proposals = proposals;
        _pids = pids;
        _layouts = layouts;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? plantType, CancellationToken cancellationToken)
    {
        var selected = plantType is (int)PlantType.Stp or (int)PlantType.Zld
            ? plantType.Value
            : (int)PlantType.Etp;

        var projects = await _projects.GetAllAsync(null, cancellationToken);

        // The services share one DbContext per request, so the reads run one after another.
        var streams = new Dictionary<long, IReadOnlyList<StreamInputDto>>();
        foreach (var project in projects)
        {
            streams[project.Id] = await _projects.GetStreamsAsync(project.Id, cancellationToken);
        }

        var model = new EpcHubViewModel { SelectedPlantType = selected };

        foreach (var type in new[] { PlantType.Etp, PlantType.Stp, PlantType.Zld })
        {
            var ofType = projects.Where(p => p.PlantType == (int)type).ToList();

            model.Plants.Add(new EpcHubPlantCard
            {
                PlantType = (int)type,
                Code = type.ToString().ToUpperInvariant(),
                ProjectCount = ofType.Count,
                DesignFlowM3PerDay = ofType.Sum(p => streams[p.Id].Sum(s => s.FlowM3PerDay))
            });
        }

        foreach (var project in projects.Where(p => p.PlantType == selected).OrderByDescending(p => p.Id))
        {
            var pids = await _pids.GetVersionsAsync(project.Id, cancellationToken);
            var layouts = await _layouts.GetVersionsAsync(project.Id, cancellationToken);
            var proposals = await _proposals.GetByProjectAsync(project.Id, cancellationToken);

            var latestPid = pids.FirstOrDefault();
            var hasStreams = streams[project.Id].Count > 0;

            if (latestPid != null && !IsApproved(latestPid))
            {
                model.OpenPidCount++;
            }

            if (layouts.Count > 0)
            {
                model.SiteLayoutCount++;
            }

            model.ProposalCount += proposals.Count;

            model.Projects.Add(new EpcHubProjectRow
            {
                Id = project.Id,
                ProjectCode = project.ProjectCode,
                Name = project.Name,
                ClientName = project.ClientName,
                Location = project.SiteLocation,
                FlowM3PerDay = streams[project.Id].Sum(s => s.FlowM3PerDay),
                Stage = latestPid != null ? $"P&ID - {latestPid.StatusName}"
                    : layouts.Count > 0 ? "Site layout"
                    : proposals.Count > 0 ? "Process design"
                    : hasStreams ? "Design basis"
                    : "Stream intake"
            });
        }

        return View(model);
    }

    /// <summary>
    /// Project picker for screens that need a projectId: site, layout, drawing, pid.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Projects(string? target, CancellationToken cancellationToken)
    {
        var (title, controllerName) = (target ?? string.Empty).ToLowerInvariant() switch
        {
            "layout" => ("Site layouts", "Layout"),
            "drawing" => ("Drawings & P&ID", "Drawing"),
            "pid" => ("P&ID", "Pid"),
            "hazop" => ("HAZOP", "Pid"),
            _ => ("Site assessments", "Site")
        };

        var projects = await _projects.GetAllAsync(null, cancellationToken);

        var model = new EpcProjectPickerViewModel
        {
            Target = (target ?? "site").ToLowerInvariant(),
            Title = title,
            ControllerName = controllerName
        };

        foreach (var project in projects.OrderByDescending(p => p.Id))
        {
            model.Projects.Add(new EpcHubProjectRow
            {
                Id = project.Id,
                ProjectCode = project.ProjectCode,
                Name = project.Name,
                ClientName = project.ClientName,
                Location = project.SiteLocation
            });
        }

        return View(model);
    }
    private static bool IsApproved(PidDiagramSummaryDto pid) =>
        string.Equals(pid.StatusName, "Approved", StringComparison.OrdinalIgnoreCase);
}

public class EpcHubViewModel
{
    public int SelectedPlantType { get; set; }

    public List<EpcHubPlantCard> Plants { get; } = new();

    public List<EpcHubProjectRow> Projects { get; } = new();

    public int OpenPidCount { get; set; }

    public int SiteLayoutCount { get; set; }

    public int ProposalCount { get; set; }

    public EpcHubPlantCard Selected => Plants.First(p => p.PlantType == SelectedPlantType);
}

public class EpcHubPlantCard
{
    public int PlantType { get; set; }

    public string Code { get; set; } = string.Empty;

    public int ProjectCount { get; set; }

    public decimal DesignFlowM3PerDay { get; set; }
}

public class EpcHubProjectRow
{
    public long Id { get; set; }

    public string ProjectCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string? Location { get; set; }

    public decimal FlowM3PerDay { get; set; }

    public string Stage { get; set; } = string.Empty;
}

public class EpcProjectPickerViewModel
{
    public string Target { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string ControllerName { get; set; } = string.Empty;

    public string ActionName { get; set; } = "Index";

    public List<EpcHubProjectRow> Projects { get; } = new();
}
