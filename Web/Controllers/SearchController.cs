
using BiogasApp.Database.Enums;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Authorization;

namespace Web.Controllers;

[Authorize]
public sealed class SearchController : Controller
{
    private const int MaxResults = 12;
    private const int MaxProjectsToScan = 50;

    private readonly IProjectService _projects;
    private readonly IPidService _pids;

    public SearchController(
        IProjectService projects,
        IPidService pids)
    {
        _projects = projects;
        _pids = pids;
    }

    [HttpGet]
    public async Task<IActionResult> Global(
        string? q,
        CancellationToken cancellationToken)
    {
        var query = q?.Trim();

        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
        {
            return Json(Array.Empty<SearchResult>());
        }

        // Search only covers EPC projects, so it needs the EPC module.
        if (!User.HasModule(AppModule.Epc))
        {
            return Json(Array.Empty<SearchResult>());
        }
        // Keep the endpoint bounded and avoid returning excessive data.
        if (query.Length > 100)
        {
            query = query[..100];
        }

        var results = new List<SearchResult>();
        var projects = await _projects.GetAllAsync(null, cancellationToken);

        foreach (var project in projects.Take(MaxProjectsToScan))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var plant = PlantLabel(project.PlantType);

            // Project search: name, code, client and site location.
            if (Matches(query,
                project.Name,
                project.ProjectCode,
                project.ClientName,
                project.SiteLocation))
            {
                results.Add(new SearchResult(
                    Type: "Project",
                    Title: $"{project.ProjectCode} · {project.Name}",
                    Meta: $"{plant} · {project.ClientName} · {project.SiteLocation}",
                    Url: Url.Action(
                        "Details",
                        "Project",
                        new { area = "Epc", projectId = project.Id }) ?? string.Empty
                ));
            }

            if (results.Count >= MaxResults)
            {
                break;
            }

            // Search the latest P&ID revision for this project.
            var versions = await _pids.GetVersionsAsync(
                project.Id,
                cancellationToken);

            var latest = versions
                .OrderByDescending(x => x.RevisionNo)
                .FirstOrDefault();

            if (latest is null)
            {
                continue;
            }

            var editorUrl = Url.Action(
                "Editor",
                "Pid",
                new
                {
                    area = "Epc",
                    projectId = project.Id,
                    pidDiagramId = latest.Id
                }) ?? string.Empty;

            if (Matches(query, latest.DrawingNo, latest.Title, latest.StatusName))
            {
                results.Add(new SearchResult(
                    Type: "Drawing",
                    Title: $"{latest.DrawingNo} · Rev {latest.RevisionNo}",
                    Meta: $"{project.ProjectCode} · P&ID · {latest.StatusName}",
                    Url: editorUrl
                ));
            }

            if (results.Count >= MaxResults)
            {
                break;
            }

            // Equipment tags and names are stored in the P&ID diagram.
            // Load the latest diagram only when searching within a project.
            var diagram = await _pids.GetAsync(latest.Id, cancellationToken);

            if (diagram is null)
            {
                continue;
            }

            foreach (var node in diagram.Nodes)
            {
                if (!Matches(query, node.Tag, node.Name))
                {
                    continue;
                }

                results.Add(new SearchResult(
                    Type: "Equipment",
                    Title: $"{node.Tag} · {node.Name}",
                    Meta: $"{project.ProjectCode} · {plant} · P&ID Rev {latest.RevisionNo}",
                    Url: editorUrl,
                    Tag: node.Tag
                ));

                if (results.Count >= MaxResults)
                {
                    break;
                }
            }

            if (results.Count >= MaxResults)
            {
                break;
            }
        }

        return Json(results);
    }

    private static bool Matches(string query, params string?[] values)
    {
        return values.Any(value =>
            !string.IsNullOrWhiteSpace(value)
            && value.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private static string PlantLabel(int plantType) => plantType switch
    {
        1 => "ETP",
        2 => "STP",
        3 => "ZLD",
        _ => "EPC"
    };

    private sealed record SearchResult(
        string Type,
        string Title,
        string Meta,
        string Url,
        string? Tag = null);
}
