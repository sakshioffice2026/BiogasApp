namespace BiogasApp.Epc.Model.ViewModel;

public class EpcSiteEditorViewModel
{
    public const string DraftNotice =
        "Draft layout for review by a qualified safety engineer. Not a compliance statement.";

    public long ProjectId { get; set; }

    public Guid ProjectKey { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public bool HasSavedSite { get; set; }

    // Serialised by the controller (camelCase) in the Biogas SiteDto shape that site-map.js reads.
    public string SiteJson { get; set; } = "{}";
}
