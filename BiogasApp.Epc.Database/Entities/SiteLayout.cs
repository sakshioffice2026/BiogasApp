using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class SiteLayout : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long ProjectId { get; set; }

    public int VersionNo { get; set; } = 1;

    public byte Origin { get; set; } = 1;

    public int RuleSetVersion { get; set; } = 1;

    public string RoadsJson { get; set; } = "[]";

    public string WarningsJson { get; set; } = "[]";

    public string? CreatedBy { get; set; }

    public Project? Project { get; set; }

    public ICollection<SiteLayoutItem> Items { get; set; } = new List<SiteLayoutItem>();
}
