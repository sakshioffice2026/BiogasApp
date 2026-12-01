using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;

namespace BiogasApp.Repositories.Contracts;

/// <summary>
/// Common datasheet register and editor for Biogas and EPC projects.
/// Source equipment is read through the datasheet source adapters; saved
/// revisions, vendor data and approvals are stored in the ds_ tables.
/// </summary>
public interface IDatasheetService
{
    /// <summary>The register for one project, with saved status and revision numbers added.</summary>
    Task<CommonDatasheetWorkspaceDto?> GetWorkspaceAsync(
        DatasheetSourceSystem system,
        string projectId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The latest saved datasheet for one equipment item, or the generated one
    /// (revision 0, Draft) when nothing has been saved yet.
    /// </summary>
    Task<CommonDatasheetDto?> GetDatasheetAsync(
        DatasheetSourceSystem system,
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves fields and vendor data. A Draft latest revision is updated in place;
    /// otherwise a new revision is created.
    /// </summary>
    Task<CommonDatasheetDto?> SaveAsync(
        SaveCommonDatasheetRequest request,
        string? user,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Submits the latest revision for review, or approves or rejects it.
    /// Throws InvalidOperationException when the decision is not allowed in the current state.
    /// </summary>
    Task DecideAsync(
        DecideCommonDatasheetRequest request,
        string? user,
        CancellationToken cancellationToken = default);
}
