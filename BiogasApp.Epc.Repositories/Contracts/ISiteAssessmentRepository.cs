using BiogasApp.Epc.Database.Entities;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface ISiteAssessmentRepository : IGenericRepository<SiteAssessment>
{
    Task<SiteAssessment?> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteAssessment?> GetByProjectForUpdateAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    void ReplaceReceptors(
        SiteAssessment assessment,
        IEnumerable<SiteReceptor> receptors);

    void ReplaceNoBuildZones(
        SiteAssessment assessment,
        IEnumerable<SiteNoBuildZone> zones);
}
