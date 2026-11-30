namespace BiogasApp.Epc.Database.Entities;

public class SiteLayoutItem : BaseEntity
{
    public long SiteLayoutId { get; set; }

    public long EquipmentItemId { get; set; }

    public string TagNo { get; set; } = string.Empty;

    public int InstanceNo { get; set; } = 1;

    public decimal X { get; set; }

    public decimal Y { get; set; }

    public decimal RotationDeg { get; set; }

    public bool IsLocked { get; set; }

    public SiteLayout? SiteLayout { get; set; }
}
