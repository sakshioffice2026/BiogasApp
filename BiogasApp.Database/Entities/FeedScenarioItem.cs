namespace BiogasApp.Database.Entities;

/// <summary>
/// One feedstock line of a <see cref="FeedScenario"/>. Mirrors the fields of
/// <see cref="ProjectFeedstockMix"/> that apply per scenario.
/// </summary>
public class FeedScenarioItem
{
    public Guid Id { get; set; }
    public Guid FeedScenarioId { get; set; }
    public Guid FeedstockId { get; set; }

    public decimal DailyTonnageTpd { get; set; }
    public decimal? CustomTsOverride { get; set; }
    public decimal? CustomVsOverride { get; set; }

    public FeedScenario? FeedScenario { get; set; }
    public Feedstock? Feedstock { get; set; }
}
