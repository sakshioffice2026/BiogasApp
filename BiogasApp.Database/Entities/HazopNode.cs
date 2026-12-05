using BiogasApp.Utilities;

namespace BiogasApp.Database.Entities;

public class HazopNode : ITenantOwned
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid HazopStudyId { get; set; }
    public Guid? PidEquipmentNodeId { get; set; }
    public int NodeNo { get; set; }
    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public string? DesignIntent { get; set; }
    public string? DesignConditions { get; set; }
    public string? LineNos { get; set; }
    public bool IsChangedInRevision { get; set; }
    public int SortOrder { get; set; }

    public HazopStudy? HazopStudy { get; set; }
    public PidEquipmentNode? PidEquipmentNode { get; set; }
    public ICollection<HazopDeviation> Deviations { get; set; } = new List<HazopDeviation>();
}