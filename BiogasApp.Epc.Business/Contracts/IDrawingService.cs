using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;

namespace BiogasApp.Epc.Business.Contracts;

public interface IDrawingService
{
    Task<IReadOnlyList<DrawingDto>> GetByProposalAsync(
        long proposalId,
        DrawingType? type = null,
        CancellationToken cancellationToken = default);

    Task<DrawingDto> GeneratePfdAsync(
        long proposalId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default);

    Task<DrawingFileDto?> GetFileAsync(
        long drawingId,
        CancellationToken cancellationToken = default);
}
