using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;

namespace BiogasApp.Epc.Business.Contracts;

/// <summary>
/// HAZOP for EPC P&amp;IDs. Every id in and out is an EPC long id encoded as a Guid
/// with <see cref="EpcIdCodec"/>, so the shared HAZOP DTOs and view models can be reused.
/// </summary>
public interface IEpcHazopService
{
    Task<HazopIndexViewModel?> GetIndexAsync(
        Guid pidDiagramId,
        CancellationToken cancellationToken = default);

    Task<EpcHazopGenerateResult> GenerateAsync(
        Guid pidDiagramId,
        string? user,
        CancellationToken cancellationToken = default);

    Task<HazopStudyDto?> GetStudyAsync(
        Guid studyId,
        CancellationToken cancellationToken = default);

    Task<HazopStudyViewModel?> GetStudyViewAsync(
        Guid studyId,
        Guid? nodeId,
        CancellationToken cancellationToken = default);

    Task<HazopDeviationDto?> SaveRowAsync(
        HazopRowSaveRequest request,
        string? user,
        CancellationToken cancellationToken = default);

    Task<HazopDeviationDto?> AddRowAsync(
        HazopAddRowRequest request,
        string? user,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteRowAsync(
        Guid deviationId,
        CancellationToken cancellationToken = default);

    Task<bool> SetStatusAsync(
        HazopSetStatusRequest request,
        string? user,
        CancellationToken cancellationToken = default);

    Task<Guid?> CreateRevisionAsync(
        Guid studyId,
        string? user,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteStudyAsync(
        Guid studyId,
        CancellationToken cancellationToken = default);

    Task<byte[]?> ExportExcelAsync(
        Guid studyId,
        CancellationToken cancellationToken = default);

    Task<byte[]?> ExportPdfAsync(
        Guid studyId,
        CancellationToken cancellationToken = default);
}

public sealed class EpcHazopGenerateResult
{
    public bool Success { get; init; }

    public Guid? StudyId { get; init; }

    public string? Error { get; init; }

    public static EpcHazopGenerateResult Ok(Guid studyId) =>
        new() { Success = true, StudyId = studyId };

    public static EpcHazopGenerateResult Fail(string error) =>
        new() { Success = false, Error = error };
}