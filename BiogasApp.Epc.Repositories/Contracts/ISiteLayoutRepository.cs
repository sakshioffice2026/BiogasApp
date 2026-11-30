using BiogasApp.Epc.Database.Entities;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface ISiteLayoutRepository : IGenericRepository<SiteLayout>
{
    Task<IReadOnlyList<SiteLayout>> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteLayout?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteLayout?> GetWithItemsAsync(
        long layoutId,
        CancellationToken cancellationToken = default);

    Task<SiteLayout?> GetForUpdateAsync(
        long layoutId,
        CancellationToken cancellationToken = default);

    Task<int> GetNextVersionNoAsync(
        long projectId,
        CancellationToken cancellationToken = default);
}
