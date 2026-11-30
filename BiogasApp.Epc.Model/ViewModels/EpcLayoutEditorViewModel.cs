namespace BiogasApp.Epc.Model.ViewModel;

public class EpcLayoutEditorViewModel
{
    public const string DraftNotice =
        "Draft layout for review by a qualified safety engineer. Not a compliance statement.";

    public static readonly string[] Zones = { "Dirty", "Process", "Gas", "Clean" };

    public static readonly string[] RuleStatuses = { "Official", "Reference", "Assumed" };

    public long ProjectId { get; set; }

    public Guid ProjectKey { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string RuleSetName { get; set; } = string.Empty;

    public int RuleSetVersion { get; set; }

    public bool IsPlotReady { get; set; }

    public Guid? ActiveLayoutKey { get; set; }

    public List<EpcLayoutVersionItem> Versions { get; set; } = new();

    // JSON blocks are serialised by the controller (camelCase) in the Biogas DTO shapes
    // that layout-editor.js reads: layoutData, equipmentData, siteData, runData.
    public string LayoutJson { get; set; } = "null";

    public string EquipmentJson { get; set; } = "[]";

    public string SiteJson { get; set; } = "{}";

    public string RunJson { get; set; } = "{}";
}

public class EpcLayoutVersionItem
{
    public Guid Key { get; set; }

    public long Id { get; set; }

    public int VersionNo { get; set; }

    public string Origin { get; set; } = string.Empty;

    public int RuleSetVersion { get; set; }
}
