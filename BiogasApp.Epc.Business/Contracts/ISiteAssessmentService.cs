

using BiogasApp.Epc.Model.DTOs;

namespace BiogasApp.Epc.Business.Contracts;

public interface ISiteAssessmentService
{
    Task<SiteAssessmentDto?> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteAssessmentDto> SaveAsync(
        SiteAssessmentDto dto,
        string? savedBy = null,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        long projectId,
        CancellationToken cancellationToken = default);
}
