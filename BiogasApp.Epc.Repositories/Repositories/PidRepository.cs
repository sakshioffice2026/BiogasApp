using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Epc.Repositories.Repositories;

public class PidRepository : GenericRepository<PidDiagram>, IPidRepository
{
    public PidRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<PidDiagram>> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.RevisionNo)
            .ToListAsync(cancellationToken);

    public async Task<PidDiagram?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(x => x.Nodes)
            .Include(x => x.Lines)
            .Include(x => x.Valves)
            .Include(x => x.Instruments)
            .AsSplitQuery()
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.RevisionNo)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PidDiagram?> GetWithDetailsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(x => x.Nodes)
            .Include(x => x.Lines)
            .Include(x => x.Valves)
            .Include(x => x.Instruments)
            .Include(x => x.Revisions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == pidDiagramId, cancellationToken);

    public async Task<PidDiagram?> GetForUpdateAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(x => x.Nodes)
            .Include(x => x.Lines)
            .Include(x => x.Valves)
            .Include(x => x.Instruments)
            .Include(x => x.Revisions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == pidDiagramId, cancellationToken);

    public async Task<IReadOnlyList<PidRevision>> GetRevisionsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
        => await Context.Set<PidRevision>()
            .AsNoTracking()
            .Where(x => x.PidDiagramId == pidDiagramId)
            .OrderByDescending(x => x.RevisionNo)
            .ToListAsync(cancellationToken);

    public async Task AddRevisionAsync(
        PidRevision revision,
        CancellationToken cancellationToken = default)
        => await Context.Set<PidRevision>().AddAsync(revision, cancellationToken);

    public async Task<int> GetNextRevisionNoAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
    {
        var max = await Context.Set<PidRevision>()
            .Where(x => x.PidDiagramId == pidDiagramId)
            .MaxAsync(x => (int?)x.RevisionNo, cancellationToken);

        return (max ?? 0) + 1;
    }
}
