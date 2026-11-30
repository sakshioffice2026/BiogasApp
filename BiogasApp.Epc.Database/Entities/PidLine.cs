namespace BiogasApp.Epc.Database.Entities;

public class PidLine : BaseEntity
{
    public long PidDiagramId { get; set; }

    public string LineNo { get; set; } = string.Empty;

    public long FromNodeId { get; set; }

    public long ToNodeId { get; set; }

    public int Medium { get; set; }

    public decimal NominalSizeMm { get; set; }

    public string? Material { get; set; }

    public bool IsInsulated { get; set; }

    public string PointsJson { get; set; } = "[]";

    public string? Notes { get; set; }

    public PidDiagram? PidDiagram { get; set; }

    public PidNode? FromNode { get; set; }

    public PidNode? ToNode { get; set; }
}
