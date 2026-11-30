namespace BiogasApp.Epc.Model.ViewModel;

public class EpcPidEditorViewModel
{
    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public long PidDiagramId { get; set; }

    public Guid DiagramKey { get; set; }

    public string DrawingNo { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public int RevisionNo { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public bool IsReadOnly { get; set; }

    public List<EpcPidRevisionItem> Revisions { get; set; } = new();
}

public class EpcPidRevisionItem
{
    public long Id { get; set; }

    public int RevisionNo { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string? Remarks { get; set; }

    public string? ChangedBy { get; set; }

    public DateTime ChangedAt { get; set; }
}
