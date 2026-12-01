using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;

namespace BiogasApp.Repositories.Contracts;

/// <summary>
/// One adapter per project system. It reads that system's own equipment and
/// produces the common datasheet shape. It never writes, and it never reads
/// the other system's data.
/// </summary>
public interface IDatasheetSourceAdapter
{
    DatasheetSourceSystem SourceSystem { get; }

    /// <summary>
    /// The register for one project: one row per source equipment item.
    /// Returns null when the project id is not valid for this system or the project is missing.
    /// Saved status and revision numbers are added later by the datasheet service.
    /// </summary>
    Task<CommonDatasheetWorkspaceDto?> GetWorkspaceAsync(
        string projectId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The datasheet generated from source data for one equipment item, before any saved revision.
    /// Returns null when the project or equipment is not found.
    /// </summary>
    Task<CommonDatasheetDto?> GetGeneratedAsync(
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken = default);
}