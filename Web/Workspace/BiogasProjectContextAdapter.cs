using BiogasApp.Repositories.Contracts;
using Web.Helpers;

namespace Web.Workspace;

/// <summary>
/// Reads legacy Biogas projects (Guid ids) through the existing project repository.
/// Nothing is written and the Guid is only ever carried as a string.
/// </summary>
public sealed class BiogasProjectContextAdapter : IProjectContextAdapter
{
    private readonly IProjectRepository _projects;

    public BiogasProjectContextAdapter(IProjectRepository projects)
    {
        _projects = projects;
    }

    public ProjectSystem System => ProjectSystem.Biogas;

    public async Task<ProjectContext?> GetContextAsync(string projectId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(projectId, out var id) || id == Guid.Empty)
        {
            return null;
        }

        var project = await _projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        return new ProjectContext(
            ProjectSystem.Biogas,
            id.ToString(),
            WorkspacePlantType.Biogas,
            project.Name,
            Code: null,
            Status: project.Status.Label());
    }

    public IReadOnlyList<ProjectModuleLink> GetModules(ProjectContext context)
    {
        var byId = new { id = context.ProjectId, details = true };
        var byProject = new { projectId = context.ProjectId };

        return new List<ProjectModuleLink>
        {
            new(WorkspaceModule.Overview, "Overview", null, "Project", "Detail", byId),
            new(WorkspaceModule.SiteAssessment, "Site assessment", null, "Site", "Edit", byProject),
            new(WorkspaceModule.SiteLayout, "Site layout", null, "Layout", "Editor", byProject),
                        new(WorkspaceModule.Pid, "P&ID", null, "Pid", "Index", byProject),
            new(WorkspaceModule.Datasheets, "Datasheets", null, "Datasheets", "Index",
                new { system = "Biogas", projectId = context.ProjectId })
        };
    }
}
