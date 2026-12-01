using BiogasApp.Database.Enums;

namespace BiogasApp.Repositories.Contracts;

/// <summary>
/// PDF and Excel exports of the common datasheets. Pass an equipment id for one
/// datasheet, or null for every equipment item of the project.
/// </summary>
public interface ICommonDatasheetExport
{
    Task<byte[]> BuildExcelAsync(
        DatasheetSourceSystem system,
        string projectId,
        string? equipmentId,
        CancellationToken cancellationToken = default);

    Task<byte[]> BuildPdfAsync(
        DatasheetSourceSystem system,
        string projectId,
        string? equipmentId,
        CancellationToken cancellationToken = default);
}
