using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class HazopAction : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long HazopDeviationId { get; set; }

    public int ActionNo { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public DateTime? DueDate { get; set; }

    public HazopActionStatus Status { get; set; } = HazopActionStatus.Open;

    public string? ClosureRemarks { get; set; }

    public DateTime? ClosedAt { get; set; }

    public string? ClosedBy { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public HazopDeviation? HazopDeviation { get; set; }
}
