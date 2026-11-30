namespace BiogasApp.Epc.Database.Entities;

public class PidValve : BaseEntity
{
    public long PidDiagramId { get; set; }

    public long PidLineId { get; set; }

    public string TagNo { get; set; } = string.Empty;

    public int ValveType { get; set; }

    public decimal NominalSizeMm { get; set; }

    public decimal PositionOnLine { get; set; } = 0.5m;

    public decimal X { get; set; }

    public decimal Y { get; set; }

    public decimal RotationDeg { get; set; }

    public bool IsNormallyOpen { get; set; } = true;

    public string? Notes { get; set; }

    public PidDiagram? PidDiagram { get; set; }

    public PidLine? PidLine { get; set; }
}
