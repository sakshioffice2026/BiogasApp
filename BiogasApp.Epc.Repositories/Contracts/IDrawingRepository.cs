using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IDrawingRepository : IGenericRepository<DrawingRecord>
{
    Task<IReadOnlyList<DrawingRecord>> GetByProposalAsync(
        long proposalId,
        DrawingType? type = null,
        CancellationToken cancellationToken = default);

    Task<DrawingRecord?> GetLatestAsync(
        long proposalId,
        DrawingType type,
        CancellationToken cancellationToken = default);

    Task<int> GetNextRevisionNoAsync(
        long proposalId,
        DrawingType type,
        CancellationToken cancellationToken = default);

    Task SupersedePreviousAsync(
        long proposalId,
        DrawingType type,
        long exceptDrawingId,
        CancellationToken cancellationToken = default);
}
