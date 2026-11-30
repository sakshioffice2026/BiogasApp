namespace Web.Workspace;

/// <summary>
/// One navigation target for a common engineering module. Holds MVC route
/// data only, so the view builds the URL and no identifiers are converted.
/// </summary>
public sealed record ProjectModuleLink(
    WorkspaceModule Module,
    string Label,
    string? Area,
    string Controller,
    string Action,
    object? RouteValues = null);

/// <summary>
/// One adapter per project system. It reads that system's own project data
/// and reports which common modules exist for it and where they live.
/// </summary>
public interface IProjectContextAdapter
{
    ProjectSystem System { get; }

    /// <summary>Returns null when the id is not valid for this system or the project is missing.</summary>
    Task<ProjectContext?> GetContextAsync(string projectId, CancellationToken cancellationToken = default);

    /// <summary>Only modules that really exist for this system are returned, in display order.</summary>
    IReadOnlyList<ProjectModuleLink> GetModules(ProjectContext context);
}
