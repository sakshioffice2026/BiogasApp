using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Epc.Repositories.Repositories;

public class SiteAssessmentRepository : GenericRepository<SiteAssessment>, ISiteAssessmentRepository
{
    public SiteAssessmentRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<SiteAssessment?> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(x => x.Receptors)
            .Include(x => x.NoBuildZones)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.ProjectId == projectId, cancellationToken);

    public async Task<SiteAssessment?> GetByProjectForUpdateAsync(
        long projectId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(x => x.Receptors)
            .Include(x => x.NoBuildZones)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.ProjectId == projectId, cancellationToken);

    public void ReplaceReceptors(
        SiteAssessment assessment,
        IEnumerable<SiteReceptor> receptors)
    {
        Context.SiteReceptors.RemoveRange(assessment.Receptors);
        assessment.Receptors.Clear();

        foreach (var receptor in receptors)
        {
            assessment.Receptors.Add(receptor);
        }
    }

    public void ReplaceNoBuildZones(
        SiteAssessment assessment,
        IEnumerable<SiteNoBuildZone> zones)
    {
        Context.SiteNoBuildZones.RemoveRange(assessment.NoBuildZones);
        assessment.NoBuildZones.Clear();

        foreach (var zone in zones)
        {
            assessment.NoBuildZones.Add(zone);
        }
    }
}
