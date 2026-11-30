namespace BiogasApp.Epc.Database.Entities;

public class PidRevision : BaseEntity
{
    public long PidDiagramId { get; set; }

    public int RevisionNo { get; set; }

    public byte Status { get; set; } = 1;

    public string? Remarks { get; set; }

    public string? SnapshotJson { get; set; }

    public string? ChangedBy { get; set; }

    public PidDiagram? PidDiagram { get; set; }
}
