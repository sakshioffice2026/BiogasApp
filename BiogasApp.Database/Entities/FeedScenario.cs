using BiogasApp.Utilities;

namespace BiogasApp.Database.Entities;

/// <summary>
/// A named feed case for a legacy Biogas project, for example "Harvest season",
/// "Monsoon" or "Lean season". Each scenario owns its own feedstock mix and can
/// be simulated separately.
/// </summary>
public class FeedScenario : ITenantOwned
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>First month of the season, 1 (January) to 12 (December).</summary>
    public int StartMonth { get; set; } = 1;

    /// <summary>Last month of the season, 1 (January) to 12 (December). May be earlier than StartMonth when the season wraps the year end.</summary>
    public int EndMonth { get; set; } = 12;

    /// <summary>Days per year this scenario applies. Used to weight annual output.</summary>
    public int OperatingDays { get; set; } = 365;

    public decimal TargetSlurryTsPercent { get; set; } = 9m;

    /// <summary>The scenario the digester is sized for. At most one per project.</summary>
    public bool IsDesignCase { get; set; }

    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Project? Project { get; set; }
    public ICollection<FeedScenarioItem> Items { get; set; } = new List<FeedScenarioItem>();
}
