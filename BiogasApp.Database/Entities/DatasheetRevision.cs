using BiogasApp.Database.Enums;

namespace BiogasApp.Database.Entities;

/// <summary>
/// One saved revision of a datasheet. Its field values and approval decisions
/// belong to this revision, so earlier revisions stay unchanged and traceable.
/// </summary>
public class DatasheetRevision
{
    public Guid Id { get; set; }
    public Guid DatasheetId { get; set; }

    public int RevisionNo { get; set; }
    public DatasheetStatus Status { get; set; } = DatasheetStatus.Draft;
    public string? Remarks { get; set; }

    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Datasheet? Datasheet { get; set; }
    public ICollection<DatasheetFieldValue> Fields { get; set; } = new List<DatasheetFieldValue>();
    public ICollection<DatasheetApproval> Approvals { get; set; } = new List<DatasheetApproval>();
}