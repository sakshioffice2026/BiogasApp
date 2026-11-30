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

    Task<DrawingFileDto?> GetFileAsync(
        long drawingId,
        CancellationToken cancellationToken = default);
}
