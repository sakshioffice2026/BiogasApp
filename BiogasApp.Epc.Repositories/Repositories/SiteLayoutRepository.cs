using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Epc.Repositories.Repositories;

public class SiteLayoutRepository : GenericRepository<SiteLayout>, ISiteLayoutRepository
{
    public SiteLayoutRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<SiteLayout>> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.VersionNo)
            .ToListAsync(cancellationToken);

    public async Task<SiteLayout?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.VersionNo)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SiteLayout?> GetWithItemsAsync(
        long layoutId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == layoutId, cancellationToken);

    public async Task<SiteLayout?> GetForUpdateAsync(
        long layoutId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == layoutId, cancellationToken);

    public async Task<int> GetNextVersionNoAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var max = await DbSet
            .Where(x => x.ProjectId == projectId)
            .MaxAsync(x => (int?)x.VersionNo, cancellationToken);

        return (max ?? 0) + 1;
    }
}
