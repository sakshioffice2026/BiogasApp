using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Database.Entities;

public class HazopStudy : ITenantOwned
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PidDiagramId { get; set; }
    public Guid? PidRevisionId { get; set; }
    public int PidRevisionNo { get; set; }
    public int StudyRevisionNo { get; set; } = 1;
    public string Title { get; set; } = string.Empty;
    public HazopStatus Status { get; set; } = HazopStatus.Draft;
    public string? Remarks { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public PidDiagram? PidDiagram { get; set; }
    public PidRevision? PidRevision { get; set; }
    public ICollection<HazopNode> Nodes { get; set; } = new List<HazopNode>();
}