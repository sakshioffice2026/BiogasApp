using System.Globalization;
using BiogasApp.Epc.Business.Contracts;

namespace Web.Workspace;

/// <summary>
/// Reads EPC projects (long ids) through the existing EPC project service.
/// Nothing is written and the long id is only ever carried as a string.
/// </summary>
public sealed class EpcProjectContextAdapter : IProjectContextAdapter
{
    private readonly IProjectService _projects;

    public EpcProjectContextAdapter(IProjectService projects)
    {
        _projects = projects;
    }

    public ProjectSystem System => ProjectSystem.Epc;

    public async Task<ProjectContext?> GetContextAsync(string projectId, CancellationToken cancellationToken = default)
    {
        if (!long.TryParse(projectId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
        {
            return null;
        }

        var project = await _projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        return new ProjectContext(
            ProjectSystem.Epc,
            id.ToString(CultureInfo.InvariantCulture),
            ToPlantType(project.PlantType),
            project.Name,
            Code: string.IsNullOrWhiteSpace(project.ProjectCode) ? null : project.ProjectCode,
            Status: null);
    }

    public IReadOnlyList<ProjectModuleLink> GetModules(ProjectContext context)
    {
        var byProject = new { projectId = context.ProjectId };

        return new List<ProjectModuleLink>
        {
            new(WorkspaceModule.Overview, "Overview", "Epc", "Project", "Details", new { id = context.ProjectId }),
            new(WorkspaceModule.SiteAssessment, "Site assessment", "Epc", "Site", "Index", byProject),
            new(WorkspaceModule.Pfd, "PFD", "Epc", "Drawing", "Index", byProject),
            new(WorkspaceModule.SiteLayout, "Site layout", "Epc", "Layout", "Index", byProject),
                       new(WorkspaceModule.Pid, "P&ID", "Epc", "Pid", "Index", byProject),
            new(WorkspaceModule.Datasheets, "Datasheets", null, "Datasheets", "Index",
                new { system = "Epc", projectId = context.ProjectId })
        };
    }

    // EPC stores plant type as an int: 1 = ETP, 2 = STP, 3 = ZLD.
    private static WorkspacePlantType ToPlantType(int plantType) => plantType switch
    {
        1 => WorkspacePlantType.Etp,
        2 => WorkspacePlantType.Stp,
        3 => WorkspacePlantType.Zld,
        _ => WorkspacePlantType.Unknown
    };
}
