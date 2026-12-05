using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Epc.Controllers;

/// <summary>EPC dashboard: pipeline, plant mix, proposals and project stages at a glance.</summary>
[Area("Epc")]
[Authorize]
public class DashboardController : Controller
{
    private readonly IEnquiryService _enquiries;
    private readonly IProposalService _proposals;
    private readonly IProjectService _projects;
    private readonly IPidService _pids;
    private readonly ILayoutService _layouts;

    public DashboardController(
        IEnquiryService enquiries,
        IProposalService proposals,
        IProjectService projects,
        IPidService pids,
        ILayoutService layouts)
    {
        _enquiries = enquiries;
        _proposals = proposals;
        _projects = projects;
        _pids = pids;
        _layouts = layouts;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // The services share one DbContext per request, so the reads run one after another.
        var enquiries = await _enquiries.GetAllAsync(null, null, cancellationToken);
        var proposals = (await _proposals.GetListAsync(null, cancellationToken)).Items;
        var projects = await _projects.GetAllAsync(null, cancellationToken);

        var model = new EpcDashboardViewModel
        {
            ProjectCount = projects.Count,
            EnquiryCount = enquiries.Count,
            OpenEnquiryCount = enquiries.Count(e =>
                e.Status == (int)EnquiryStatus.Draft || e.Status == (int)EnquiryStatus.Submitted),
            ProposalCount = proposals.Count,
            ApprovedProposalCount = proposals.Count(p => p.Status == (int)ProposalStatus.Approved),
            PipelineValue = proposals
                .Where(p => p.Status != (int)ProposalStatus.Rejected && p.Status != (int)ProposalStatus.Revised)
                .Sum(p => p.TotalCost),
            ApprovedValue = proposals
                .Where(p => p.Status == (int)ProposalStatus.Approved)
                .Sum(p => p.TotalCost)
        };

        foreach (var status in Enum.GetValues<EnquiryStatus>())
        {
            model.EnquiryStatuses.Add(new EpcDashboardCount
            {
                Label = status == EnquiryStatus.ProposalCreated ? "Proposal created" : status.ToString(),
                Count = enquiries.Count(e => e.Status == (int)status)
            });
        }

        foreach (var status in Enum.GetValues<ProposalStatus>())
        {
            model.ProposalStatuses.Add(new EpcDashboardCount
            {
                Label = status.ToString(),
                Count = proposals.Count(p => p.Status == (int)status)
            });
        }

        var streams = new Dictionary<long, IReadOnlyList<StreamInputDto>>();
        foreach (var project in projects)
        {
            streams[project.Id] = await _projects.GetStreamsAsync(project.Id, cancellationToken);
        }

        foreach (var type in new[] { PlantType.Etp, PlantType.Stp, PlantType.Zld })
        {
            var ofType = projects.Where(p => p.PlantType == (int)type).ToList();
            model.Plants.Add(new EpcDashboardPlant
            {
                PlantType = (int)type,
                Code = type.ToString().ToUpperInvariant(),
                ProjectCount = ofType.Count,
                FlowM3PerDay = ofType.Sum(p => streams[p.Id].Sum(s => s.FlowM3PerDay))
            });
        }

        foreach (var project in projects.OrderByDescending(p => p.Id))
        {
            var pids = await _pids.GetVersionsAsync(project.Id, cancellationToken);
            var layouts = await _layouts.GetVersionsAsync(project.Id, cancellationToken);
            var projectProposals = proposals.Where(p => p.ProjectId == project.Id).ToList();

            var latestPid = pids.FirstOrDefault();
            var hasStreams = streams[project.Id].Count > 0;
            var pidApproved = latestPid != null
                && string.Equals(latestPid.StatusName, "Approved", StringComparison.OrdinalIgnoreCase);

            if (latestPid != null && !pidApproved)
            {
                model.OpenPidCount++;
            }

            if (layouts.Count > 0)
            {
                model.SiteLayoutCount++;
            }

            // 0 stream intake, 1 design basis, 2 process design, 3 site layout, 4 P&ID
            var stageIndex = latestPid != null ? 4
                : layouts.Count > 0 ? 3
                : projectProposals.Count > 0 ? 2
                : hasStreams ? 1
                : 0;

            if (model.RecentProjects.Count < 8)
            {
                model.RecentProjects.Add(new EpcDashboardProject
                {
                    Id = project.Id,
                    ProjectCode = project.ProjectCode,
                    Name = project.Name,
                    ClientName = project.ClientName,
                    PlantType = project.PlantType,
                    PlantCode = ((PlantType)project.PlantType).ToString().ToUpperInvariant(),
                    FlowM3PerDay = streams[project.Id].Sum(s => s.FlowM3PerDay),
                    StageIndex = stageIndex,
                    Stage = stageIndex switch
                    {
                        4 => $"P&ID - {latestPid!.StatusName}",
                        3 => "Site layout",
                        2 => "Process design",
                        1 => "Design basis",
                        _ => "Stream intake"
                    }
                });
            }
        }

        model.RecentEnquiries = enquiries
            .OrderByDescending(e => e.CreatedAt)
            .Take(5)
            .Select(e => new EpcDashboardEnquiry
            {
                Id = e.Id,
                EnquiryNo = e.EnquiryNo,
                ProjectName = e.ProjectName,
                ClientName = e.ClientName,
                StatusName = ((EnquiryStatus)e.Status).ToString(),
                CreatedAt = e.CreatedAt
            })
            .ToList();

        model.RecentProposals = proposals
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .Select(p => new EpcDashboardProposal
            {
                Id = p.Id,
                ProposalNo = p.ProposalNo,
                VersionNo = p.VersionNo,
                ProjectName = p.ProjectName,
                ClientName = p.ClientName,
                StatusName = p.StatusName,
                CurrencyCode = p.CurrencyCode,
                TotalCost = p.TotalCost
            })
            .ToList();

        return View(model);
    }
}

public class EpcDashboardViewModel
{
    public int ProjectCount { get; set; }

    public int EnquiryCount { get; set; }

    public int OpenEnquiryCount { get; set; }

    public int ProposalCount { get; set; }

    public int ApprovedProposalCount { get; set; }

    public decimal PipelineValue { get; set; }

    public decimal ApprovedValue { get; set; }

    public int OpenPidCount { get; set; }

    public int SiteLayoutCount { get; set; }

    public List<EpcDashboardCount> EnquiryStatuses { get; } = new();

    public List<EpcDashboardCount> ProposalStatuses { get; } = new();

    public List<EpcDashboardPlant> Plants { get; } = new();

    public List<EpcDashboardProject> RecentProjects { get; } = new();

    public List<EpcDashboardEnquiry> RecentEnquiries { get; set; } = new();

    public List<EpcDashboardProposal> RecentProposals { get; set; } = new();
}

public class EpcDashboardCount
{
    public string Label { get; set; } = string.Empty;

    public int Count { get; set; }
}

public class EpcDashboardPlant
{
    public int PlantType { get; set; }

    public string Code { get; set; } = string.Empty;

    public int ProjectCount { get; set; }

    public decimal FlowM3PerDay { get; set; }
}

public class EpcDashboardProject
{
    public long Id { get; set; }

    public string ProjectCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public int PlantType { get; set; }

    public string PlantCode { get; set; } = string.Empty;

    public decimal FlowM3PerDay { get; set; }

    public string Stage { get; set; } = string.Empty;

    public int StageIndex { get; set; }
}

public class EpcDashboardEnquiry
{
    public long Id { get; set; }

    public string EnquiryNo { get; set; } = string.Empty;

    public string ProjectName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string StatusName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}

public class EpcDashboardProposal
{
    public long Id { get; set; }

    public string ProposalNo { get; set; } = string.Empty;

    public int VersionNo { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string StatusName { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = "INR";

    public decimal TotalCost { get; set; }
}
