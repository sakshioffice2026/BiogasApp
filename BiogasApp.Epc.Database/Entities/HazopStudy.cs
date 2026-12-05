using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class HazopStudy : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long PidDiagramId { get; set; }

    public long? PidRevisionId { get; set; }

    public int PidRevisionNo { get; set; }

    public int StudyRevisionNo { get; set; } = 1;

    public string Title { get; set; } = string.Empty;

    /// <summary>0 = Draft, 1 = InReview, 2 = Approved.</summary>
    public byte Status { get; set; }

    public string? Remarks { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public PidDiagram? PidDiagram { get; set; }

    public PidRevision? PidRevision { get; set; }

    public ICollection<HazopNode> Nodes { get; set; } = new List<HazopNode>();
}
