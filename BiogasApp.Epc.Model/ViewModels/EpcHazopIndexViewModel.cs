namespace BiogasApp.Epc.Model.ViewModel;

public class EpcHazopIndexViewModel
{
    public long PidDiagramId { get; set; }

    public long? ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string DrawingNo { get; set; } = string.Empty;

    public string DiagramTitle { get; set; } = string.Empty;

    public int PidRevisionNo { get; set; }

    public bool IsPidReadOnly { get; set; }

    public List<EpcHazopStudyListItemViewModel> Studies { get; set; } = new();
}

public class EpcHazopStudyListItemViewModel
{
    public long Id { get; set; }

    public int StudyRevisionNo { get; set; }

    public int PidRevisionNo { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>0 = Draft, 1 = InReview, 2 = Approved.</summary>
    public byte Status { get; set; }

    public int NodeCount { get; set; }

    public int DeviationCount { get; set; }

    public int HighRiskCount { get; set; }

    public int MissingSafeguardCount { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }
}
