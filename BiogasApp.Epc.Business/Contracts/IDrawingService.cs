using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;

namespace BiogasApp.Epc.Business.Contracts;

public interface IDrawingService
{
    Task<IReadOnlyList<DrawingDto>> GetByProjectAsync(
    long projectId,
    DrawingType? type = null,
    CancellationToken cancellationToken = default);

    Task<DrawingDto> GeneratePfdAsync(
        long projectId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingDto> GenerateEquipmentListAsync(
        long projectId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingDto> GenerateInstrumentScheduleAsync(
        long projectId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingDto> GenerateHydraulicProfileAsync(
        long projectId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingDto> GenerateElectricalLoadListAsync(
        long projectId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingFileDto?> GetFileAsync(
        long drawingId,
        CancellationToken cancellationToken = default);
}
