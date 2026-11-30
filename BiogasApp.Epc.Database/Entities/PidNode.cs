namespace BiogasApp.Epc.Database.Entities;

public class PidNode : BaseEntity
{
    public long PidDiagramId { get; set; }

    public long? EquipmentItemId { get; set; }

    public string TagNo { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int SymbolType { get; set; }

    public int StageNo { get; set; }

    public int InstanceNo { get; set; } = 1;

    public decimal X { get; set; }

    public decimal Y { get; set; }

    public decimal RotationDeg { get; set; }

    public bool IsLocked { get; set; }

    public PidDiagram? PidDiagram { get; set; }

    public EquipmentItem? EquipmentItem { get; set; }
}
