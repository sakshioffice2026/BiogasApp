using BiogasApp.Database.Entities;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;

namespace BiogasApp.Repositories.Contracts;

public interface IHazopRepository
{
    Task<HazopIndexViewModel?> GetIndexAsync(Guid pidDiagramId, CancellationToken cancellationToken = default);

    Task<PidDiagram?> GetDiagramForGenerationAsync(Guid pidDiagramId, CancellationToken cancellationToken = default);

    Task<List<HazopRuleTemplate>> GetActiveRulesAsync(CancellationToken cancellationToken = default);

    Task<Guid> CreateStudyAsync(HazopStudy study, CancellationToken cancellationToken = default);

    Task<bool> ReplaceStudyContentAsync(Guid studyId, List<HazopNode> nodes, string? user, CancellationToken cancellationToken = default);

    Task<HazopStudyDto?> GetStudyAsync(Guid studyId, CancellationToken cancellationToken = default);

    Task<HazopDeviationDto?> SaveRowAsync(HazopRowSaveRequest request, string? user, CancellationToken cancellationToken = default);

    Task<HazopDeviationDto?> AddRowAsync(HazopAddRowRequest request, string? user, CancellationToken cancellationToken = default);

    Task<bool> DeleteRowAsync(Guid deviationId, CancellationToken cancellationToken = default);

    Task<bool> SetStatusAsync(HazopSetStatusRequest request, string? user, CancellationToken cancellationToken = default);

    Task<Guid?> CreateRevisionAsync(Guid studyId, string? user, CancellationToken cancellationToken = default);

    Task<bool> DeleteStudyAsync(Guid studyId, CancellationToken cancellationToken = default);
}