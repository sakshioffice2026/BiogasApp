using BiogasApp.Epc.Model.DTOs;

namespace BiogasApp.Epc.Business.Contracts;

public interface ILayoutService
{
    Task<IReadOnlyList<SiteLayoutSummaryDto>> GetVersionsAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteLayoutDto?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<SiteLayoutDto?> GetAsync(
        long layoutId,
        CancellationToken cancellationToken = default);

    Task<SiteLayoutDto> GenerateAsync(
        long projectId,
        string? createdBy = null,
        CancellationToken cancellationToken = default);

    Task<SiteLayoutDto> SaveItemsAsync(
        long layoutId,
        IReadOnlyList<SiteLayoutItemDto> items,
        string? savedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingFileDto> ExportDxfAsync(
        long layoutId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);
}
