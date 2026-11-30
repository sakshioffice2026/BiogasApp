namespace BiogasApp.Epc.Model.DTOs;

public class PidDiagramSummaryDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string DrawingNo { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public int RevisionNo { get; set; }

    public int Status { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public int NodeCount { get; set; }

    public int LineCount { get; set; }

    public int ValveCount { get; set; }

    public int InstrumentCount { get; set; }

    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
