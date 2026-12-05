using BiogasApp.Database.Enums;

namespace BiogasApp.Database.Entities;

public class HazopRuleTemplate
{
    public Guid Id { get; set; }
    public string EquipmentType { get; set; } = string.Empty;
    public GuideWord GuideWord { get; set; }
    public HazopParameter Parameter { get; set; }
    public string? DefaultCauses { get; set; }
    public string? DefaultConsequences { get; set; }
    public string? RecommendedSafeguards { get; set; }
    public string? RequiredSafeguardType { get; set; }
    public string? RecommendedAction { get; set; }
    public int DefaultSeverity { get; set; }
    public int DefaultLikelihood { get; set; }
    public string? SourceNote { get; set; }
    public bool EngineerConfirmed { get; set; }
    public string? ConfirmedBy { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}