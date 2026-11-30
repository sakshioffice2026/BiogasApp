namespace BiogasApp.Epc.Database.Entities;

public class PidInstrument : BaseEntity
{
    public long PidDiagramId { get; set; }

    public long? PidLineId { get; set; }

    public long? PidNodeId { get; set; }

    public string TagNo { get; set; } = string.Empty;

    public int InstrumentType { get; set; }

    public string? Service { get; set; }

    public decimal? RangeMin { get; set; }

    public decimal? RangeMax { get; set; }

    public string? Unit { get; set; }

    public decimal X { get; set; }

    public decimal Y { get; set; }

    public string? Notes { get; set; }

    public PidDiagram? PidDiagram { get; set; }

    public PidLine? PidLine { get; set; }

    public PidNode? PidNode { get; set; }
}
