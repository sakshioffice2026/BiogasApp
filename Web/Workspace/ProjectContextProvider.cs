namespace Web.Workspace;

/// <summary>A project context together with the modules its system offers.</summary>
public sealed record ProjectWorkspace(
    ProjectContext Context,
    IReadOnlyList<ProjectModuleLink> Modules);

public interface IProjectContextProvider
{
    /// <summary>Returns null when the project is missing or the id is not valid for that system.</summary>
    Task<ProjectWorkspace?> GetAsync(
        ProjectSystem system,
        string projectId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Picks the adapter that matches the project system. Results are cached for the
/// current request only, so the shell can ask more than once without extra reads.
/// </summary>
public sealed class ProjectContextProvider : IProjectContextProvider
{
    private readonly IReadOnlyDictionary<ProjectSystem, IProjectContextAdapter> _adapters;
    private readonly Dictionary<string, ProjectWorkspace?> _cache = new();

    public ProjectContextProvider(IEnumerable<IProjectContextAdapter> adapters)
    {
        _adapters = adapters.ToDictionary(a => a.System);
    }

    public async Task<ProjectWorkspace?> GetAsync(
        ProjectSystem system,
        string projectId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(projectId) || !_adapters.TryGetValue(system, out var adapter))
        {
            return null;
        }

        var key = $"{system}:{projectId}";
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var context = await adapter.GetContextAsync(projectId, cancellationToken);
        var workspace = context is null
            ? null
            : new ProjectWorkspace(context, adapter.GetModules(context));

        _cache[key] = workspace;
        return workspace;
    }
}
