using BiogasApp.Database.Entities;

namespace BiogasApp.Repositories.Contracts;

public interface IFeedScenarioRepository
{
    /// <summary>All scenarios of a project with their items and feedstocks, in display order.</summary>
    Task<List<FeedScenario>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>One scenario with its items and feedstocks, or null.</summary>
    Task<FeedScenario?> GetAsync(Guid scenarioId, CancellationToken cancellationToken = default);

    /// <summary>Adds a scenario. The first scenario of a project becomes the design case.</summary>
    Task<FeedScenario> AddAsync(FeedScenario scenario, CancellationToken cancellationToken = default);

    /// <summary>Updates scenario fields and replaces its items.</summary>
    Task UpdateAsync(FeedScenario scenario, CancellationToken cancellationToken = default);

    /// <summary>Deletes a scenario. Runs created from it keep their results but lose the link.</summary>
    Task DeleteAsync(Guid scenarioId, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(Guid projectId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Marks one scenario as the design case and clears the flag on the others.</summary>
    Task SetDesignCaseAsync(Guid projectId, Guid scenarioId, CancellationToken cancellationToken = default);

    /// <summary>Latest simulation run per scenario for a project, keyed by scenario id.</summary>
    Task<Dictionary<Guid, SimulationRun>> GetLatestRunsByScenarioAsync(Guid projectId, CancellationToken cancellationToken = default);
}
