using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class HazopDeviation : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long HazopNodeId { get; set; }

    /// <summary>Id of the shared hazop_rule_templates row (no foreign key, separate context).</summary>
    public Guid? RuleTemplateId { get; set; }

    public GuideWord GuideWord { get; set; }

    public HazopParameter Parameter { get; set; }

    public string Deviation { get; set; } = string.Empty;

    public string? Causes { get; set; }

    public string? Consequences { get; set; }

    public string? Safeguards { get; set; }

    public bool HasMissingSafeguard { get; set; }

    public string? MissingSafeguardNote { get; set; }

    public int Severity { get; set; }

    public int Likelihood { get; set; }

    public int RiskScore { get; set; }

    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;

    public string? RecommendedAction { get; set; }

    public bool IsGenerated { get; set; } = true;

    public bool IsReviewed { get; set; }

    public bool IsChangedInRevision { get; set; }

    public int SortOrder { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public HazopNode? HazopNode { get; set; }

    public ICollection<HazopAction> Actions { get; set; } = new List<HazopAction>();
}
