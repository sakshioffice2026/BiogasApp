using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
namespace BiogasApp.Epc.Business.Contracts;

public interface IPidService
{
    Task<IReadOnlyList<PidDiagramSummaryDto>> GetVersionsAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<PidDiagramSummaryDto?> GetLatestSummaryAsync(
        long projectId,
        CancellationToken cancellationToken = default);

    Task<PidDiagramDto?> GetAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    Task<PidDiagramSummaryDto> GenerateAsync(
        long projectId,
        string? createdBy = null,
        CancellationToken cancellationToken = default);

    Task<PidDiagramSummaryDto> ApproveAsync(
        long pidDiagramId,
        string? approvedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<DrawingFileDto> ExportDxfAsync(
        long pidDiagramId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingFileDto> ExportPdfAsync(
        long pidDiagramId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);


    Task<IReadOnlyList<EpcPidRevisionItem>> GetRevisionsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default);

    Task<PidDiagramDto?> SaveAsync(
        PidDiagramDto dto,
        string? changedBy = null,
        CancellationToken cancellationToken = default);

    Task<bool> ChangeStatusAsync(
        long pidDiagramId,
        byte status,
        string? changedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<bool> CreateRevisionAsync(
        long pidDiagramId,
        string? changedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default);
}
