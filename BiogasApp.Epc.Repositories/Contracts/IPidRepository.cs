using BiogasApp.Epc.Database.Entities;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IPidRepository : IGenericRepository<PidDiagram>
{
    Task<IReadOnlyList<PidDiagram>> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<PidDiagram?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<PidDiagram?> GetWithDetailsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    Task<PidDiagram?> GetForUpdateAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PidRevision>> GetRevisionsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    Task AddRevisionAsync(
        PidRevision revision,
        CancellationToken cancellationToken = default);

    Task<int> GetNextRevisionNoAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);
}
