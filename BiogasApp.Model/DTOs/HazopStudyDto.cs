using BiogasApp.Database.Enums;

namespace BiogasApp.Model.DTOs;

public class HazopStudyDto
{
    public Guid Id { get; set; }
    public Guid PidDiagramId { get; set; }
    public Guid? PidRevisionId { get; set; }
    public int PidRevisionNo { get; set; }
    public int StudyRevisionNo { get; set; }
    public string Title { get; set; } = string.Empty;
    public string DrawingNo { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public HazopStatus Status { get; set; }
    public string? Remarks { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public HazopSummaryDto Summary { get; set; } = new();
    public List<HazopNodeDto> Nodes { get; set; } = new();
}

public class HazopSummaryDto
{
    public int NodeCount { get; set; }
    public int DeviationCount { get; set; }
    public int HighRiskCount { get; set; }
    public int MissingSafeguardCount { get; set; }
    public int OpenActionCount { get; set; }
}

public class HazopNodeDto
{
    public Guid Id { get; set; }
    public Guid? PidEquipmentNodeId { get; set; }
    public int NodeNo { get; set; }
    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public string? DesignIntent { get; set; }
    public string? DesignConditions { get; set; }
    public string? LineNos { get; set; }
    public bool IsChangedInRevision { get; set; }
    public List<HazopDeviationDto> Deviations { get; set; } = new();
}

public class HazopDeviationDto
{
    public Guid Id { get; set; }
    public Guid HazopNodeId { get; set; }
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
    public RiskLevel RiskLevel { get; set; }
    public string? RecommendedAction { get; set; }
    public bool IsGenerated { get; set; }
    public bool IsReviewed { get; set; }
    public bool IsChangedInRevision { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<HazopActionDto> Actions { get; set; } = new();
}

public class HazopActionDto
{
    public Guid Id { get; set; }
    public Guid HazopDeviationId { get; set; }
    public int ActionNo { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Owner { get; set; }
    public DateTime? DueDate { get; set; }
    public HazopActionStatus Status { get; set; }
    public string? ClosureRemarks { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

public class HazopRuleTemplateDto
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
    public bool IsActive { get; set; }
}