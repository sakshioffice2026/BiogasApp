using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
using BiogasApp.Model.DTOs;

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

    Task<EpcLayoutEditorViewModel?> GetEditorAsync(
        long projectId,
        long? layoutId = null,
        CancellationToken cancellationToken = default);

    Task<LayoutDto> GenerateDraftAsync(
        long projectId,
        IReadOnlyList<LayoutItemDto> lockedItems,
        CancellationToken cancellationToken = default);

    Task<LayoutDto> EvaluateAsync(
        long projectId,
        LayoutDto layout,
        CancellationToken cancellationToken = default);

    Task<LayoutDto> SaveVersionAsync(
        long projectId,
        LayoutDto layout,
        string? savedBy = null,
        CancellationToken cancellationToken = default);

    Task<LayoutDto?> GetVersionAsync(
        long layoutId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteVersionAsync(
        long layoutId,
        CancellationToken cancellationToken = default);
}
