using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Database.Entities;

/// <summary>
/// One datasheet per source equipment item, shared by Biogas and EPC.
/// The source ids are strings (a Guid for Biogas, a long for EPC) and carry no
/// foreign key, so neither project system is linked directly to the other.
/// </summary>
public class Datasheet : ITenantOwned
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DatasheetSourceSystem SourceSystem { get; set; }
    public string SourceProjectId { get; set; } = string.Empty;
    public string SourceEquipmentId { get; set; } = string.Empty;

    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;

    /// <summary>Revision number of the latest revision; 0 until the first one is saved.</summary>
    public int CurrentRevisionNo { get; set; }
    public DatasheetStatus Status { get; set; } = DatasheetStatus.Draft;

    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DatasheetRevision> Revisions { get; set; } = new List<DatasheetRevision>();
    public DatasheetVendorData? VendorData { get; set; }
}