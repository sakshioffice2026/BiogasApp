using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class PidDiagram : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long ProjectId { get; set; }

    public string DrawingNo { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public int RevisionNo { get; set; } = 1;

    public byte Status { get; set; } = 1;

    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? CreatedBy { get; set; }

    public Project? Project { get; set; }

    public ICollection<PidNode> Nodes { get; set; } = new List<PidNode>();

    public ICollection<PidLine> Lines { get; set; } = new List<PidLine>();

    public ICollection<PidValve> Valves { get; set; } = new List<PidValve>();

    public ICollection<PidInstrument> Instruments { get; set; } = new List<PidInstrument>();

    public ICollection<PidRevision> Revisions { get; set; } = new List<PidRevision>();
}
