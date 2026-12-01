using BiogasApp.Database.Enums;

namespace BiogasApp.Database.Entities;

/// <summary>
/// One approval step recorded against a datasheet revision: who submitted,
/// approved or rejected it, and when.
/// </summary>
public class DatasheetApproval
{
    public Guid Id { get; set; }
    public Guid DatasheetRevisionId { get; set; }

    public DatasheetApprovalDecision Decision { get; set; }
    public string? Comments { get; set; }

    public string? DecidedBy { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;

    public DatasheetRevision? DatasheetRevision { get; set; }
}