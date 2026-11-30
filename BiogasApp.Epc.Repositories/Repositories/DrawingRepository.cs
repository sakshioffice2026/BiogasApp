using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Epc.Repositories.Repositories;

public class DrawingRepository : GenericRepository<DrawingRecord>, IDrawingRepository
{
    private const byte StatusDraft = 1;
    private const byte StatusSuperseded = 5;

    public DrawingRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<DrawingRecord>> GetByProposalAsync(
        long proposalId,
        DrawingType? type = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Where(x => x.ProposalId == proposalId);

        if (type.HasValue)
        {
            query = query.Where(x => x.DrawingType == type.Value);
        }

        return await query
            .OrderBy(x => x.DrawingType)
            .ThenByDescending(x => x.RevisionNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<DrawingRecord?> GetLatestAsync(
        long proposalId,
        DrawingType type,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Where(x => x.ProposalId == proposalId && x.DrawingType == type)
            .OrderByDescending(x => x.RevisionNo)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<int> GetNextRevisionNoAsync(
        long proposalId,
        DrawingType type,
        CancellationToken cancellationToken = default)
    {
        var max = await DbSet
            .Where(x => x.ProposalId == proposalId && x.DrawingType == type)
            .MaxAsync(x => (int?)x.RevisionNo, cancellationToken);

        return (max ?? 0) + 1;
    }

    public async Task SupersedePreviousAsync(
        long proposalId,
        DrawingType type,
        long exceptDrawingId,
        CancellationToken cancellationToken = default)
    {
        var previous = await DbSet
            .Where(x => x.ProposalId == proposalId
                        && x.DrawingType == type
                        && x.Id != exceptDrawingId
                        && x.Status == StatusDraft)
            .ToListAsync(cancellationToken);

        foreach (var drawing in previous)
        {
            drawing.Status = StatusSuperseded;
            drawing.UpdatedAt = DateTime.UtcNow;
        }

        if (previous.Count > 0)
        {
            await Context.SaveChangesAsync(cancellationToken);
        }
    }
}
