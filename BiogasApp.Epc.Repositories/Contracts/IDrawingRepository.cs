using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IDrawingRepository : IGenericRepository<DrawingRecord>
{
    Task<IReadOnlyList<DrawingRecord>> GetByProjectAsync(
    long projectId,
    DrawingType? type = null,
    CancellationToken cancellationToken = default);

    Task<DrawingRecord?> GetLatestAsync(
        long projectId,
        DrawingType type,
        CancellationToken cancellationToken = default);

    Task<int> GetNextRevisionNoAsync(
        long projectId,
        DrawingType type,
        CancellationToken cancellationToken = default);

    Task SupersedePreviousAsync(
        long projectId,
        DrawingType type,
        long exceptDrawingId,
        CancellationToken cancellationToken = default);
}
