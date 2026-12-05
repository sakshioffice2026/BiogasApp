using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;

namespace BiogasApp.Model.ViewModel;

public class HazopIndexViewModel
{
    public Guid PidDiagramId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid SimulationRunId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string DrawingNo { get; set; } = string.Empty;
    public string DiagramTitle { get; set; } = string.Empty;
    public int PidRevisionNo { get; set; }
    public bool IsPidReadOnly { get; set; }
    public List<HazopStudyListItemDto> Studies { get; set; } = new();
}

public class HazopStudyListItemDto
{
    public Guid Id { get; set; }
    public int StudyRevisionNo { get; set; }
    public int PidRevisionNo { get; set; }
    public string Title { get; set; } = string.Empty;
    public HazopStatus Status { get; set; }
    public int NodeCount { get; set; }
    public int DeviationCount { get; set; }
    public int HighRiskCount { get; set; }
    public int MissingSafeguardCount { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class HazopStudyViewModel
{
    public HazopStudyDto Study { get; set; } = new();
    public Guid? SelectedNodeId { get; set; }
    public bool IsReadOnly { get; set; }
    public bool PidRevisionChanged { get; set; }
    public string Disclaimer { get; set; } = "Draft for review by a qualified safety engineer.";
}

public class HazopRowSaveRequest
{
    public Guid DeviationId { get; set; }
    public string? Causes { get; set; }
    public string? Consequences { get; set; }
    public string? Safeguards { get; set; }
    public int Severity { get; set; }
    public int Likelihood { get; set; }
    public string? RecommendedAction { get; set; }
    public string? ActionOwner { get; set; }
    public DateTime? ActionDueDate { get; set; }
    public HazopActionStatus? ActionStatus { get; set; }
    public bool IsReviewed { get; set; }
}

public class HazopAddRowRequest
{
    public Guid HazopNodeId { get; set; }
    public GuideWord GuideWord { get; set; }
    public HazopParameter Parameter { get; set; }
    public string? Deviation { get; set; }
}

public class HazopSetStatusRequest
{
    public Guid StudyId { get; set; }
    public HazopStatus Status { get; set; }
    public string? Remarks { get; set; }
}