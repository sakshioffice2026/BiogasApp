using BiogasApp.Epc.Database.Entities;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IEpcHazopRepository
{
    /// <summary>Studies of a P&amp;ID, newest first, with nodes and deviations loaded (no tracking).</summary>
    Task<IReadOnlyList<HazopStudy>> GetStudiesByDiagramAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    /// <summary>One study with nodes, deviations and actions loaded (no tracking).</summary>
    Task<HazopStudy?> GetStudyAsync(
        long studyId,
        CancellationToken cancellationToken = default);

    /// <summary>One study header, tracked, for status or remarks changes.</summary>
    Task<HazopStudy?> GetStudyForUpdateAsync(
        long studyId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new study with its nodes and deviations. Sets the next study revision number
    /// and the current P&amp;ID revision number and id. Returns the new study id.
    /// </summary>
    Task<long> CreateStudyAsync(
        HazopStudy study,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the nodes of a study with the given nodes (used when regenerating)
    /// and refreshes the study's P&amp;ID revision number.
    /// </summary>
    Task<bool> ReplaceStudyContentAsync(
        long studyId,
        IReadOnlyList<HazopNode> nodes,
        string? user,
        CancellationToken cancellationToken = default);

    Task<HazopNode?> GetNodeAsync(
        long nodeId,
        CancellationToken cancellationToken = default);

    /// <summary>One deviation with its actions loaded, tracked, for row edits.</summary>
    Task<HazopDeviation?> GetDeviationForUpdateAsync(
        long deviationId,
        CancellationToken cancellationToken = default);

    Task<int> GetNextDeviationSortOrderAsync(
        long hazopNodeId,
        CancellationToken cancellationToken = default);

    Task<HazopDeviation> AddDeviationAsync(
        HazopDeviation deviation,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteDeviationAsync(
        long deviationId,
        CancellationToken cancellationToken = default);

    /// <summary>Copies a study (nodes, deviations, actions) into the next study revision. Returns the new study id.</summary>
    Task<long?> CreateRevisionAsync(
        long studyId,
        string? user,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteStudyAsync(
        long studyId,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}