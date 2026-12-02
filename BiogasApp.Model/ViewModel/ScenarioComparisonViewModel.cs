using BiogasApp.Model.DTOs;

namespace BiogasApp.Model.ViewModel;

public enum ScenarioLoadingStatus
{
    NotRun,
    Unknown,
    UnderLoaded,
    Healthy,
    NearLimit,
    Overloaded
}

public class ScenarioRowViewModel
{
    public FeedScenarioDto Scenario { get; set; } = new();

    public bool HasRun { get; set; }
    public Guid? RunId { get; set; }
    public int? RunVersion { get; set; }

    public decimal TotalFeedTpd { get; set; }
    public decimal BlendedVsTpd { get; set; }
    public decimal RawBiogasNm3Day { get; set; }
    public decimal NetCbgKgDay { get; set; }
}

public class ScenarioComparisonViewModel
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;

    public List<ScenarioRowViewModel> Scenarios { get; set; } = new();

    /// <summary>Working volume of the digester sized for the design-case scenario. Null until the design case has been run.</summary>
    public decimal? DesignWorkingVolumeM3 { get; set; }

    /// <summary>Organic loading limit used for the project's digester regime (kg VS per m3 per day).</summary>
    public decimal OlrDesignLimitKgVsM3Day { get; set; } = 3.5m;

    /// <summary>Loading at or above this percent of the limit is flagged. Default value, not a validated criterion.</summary>
    public decimal NearLimitPercent { get; set; } = 85m;

    /// <summary>Loading below this percent of the limit is flagged as under-loaded. Default value, not a validated criterion.</summary>
    public decimal UnderLoadedPercent { get; set; } = 60m;

    private IEnumerable<ScenarioRowViewModel> Completed => Scenarios.Where(s => s.HasRun);

    public bool HasResults => Completed.Any();

    public int MissingRunCount => Scenarios.Count(s => !s.HasRun);

    public int TotalOperatingDays => Scenarios.Sum(s => s.Scenario.OperatingDays);

    public bool DaysLookInconsistent => Scenarios.Count > 0 && TotalOperatingDays != 365;

    public decimal MaxRawBiogasNm3Day => Completed.Any() ? Completed.Max(s => s.RawBiogasNm3Day) : 0m;

    public decimal? GuaranteedCbgKgDay => HasResults ? Completed.Min(s => s.NetCbgKgDay) : null;

    public decimal? WeightedAverageCbgKgDay
    {
        get
        {
            var days = Completed.Sum(s => s.Scenario.OperatingDays);
            if (days <= 0)
            {
                return null;
            }

            return Completed.Sum(s => s.NetCbgKgDay * s.Scenario.OperatingDays) / days;
        }
    }

    public decimal? AnnualCbgTonnes => HasResults
        ? Completed.Sum(s => s.NetCbgKgDay * s.Scenario.OperatingDays) / 1000m
        : null;

    /// <summary>Scenario VS load against the fixed design digester, as a percent of the loading limit.</summary>
    public decimal? GetLoadingPercent(ScenarioRowViewModel row)
    {
        if (!row.HasRun || DesignWorkingVolumeM3 is null or <= 0 || OlrDesignLimitKgVsM3Day <= 0)
        {
            return null;
        }

        var olr = row.BlendedVsTpd * 1000m / DesignWorkingVolumeM3.Value;
        return olr / OlrDesignLimitKgVsM3Day * 100m;
    }

    public ScenarioLoadingStatus GetStatus(ScenarioRowViewModel row)
    {
        if (!row.HasRun)
        {
            return ScenarioLoadingStatus.NotRun;
        }

        var percent = GetLoadingPercent(row);
        if (percent is null)
        {
            return ScenarioLoadingStatus.Unknown;
        }

        if (percent > 100m)
        {
            return ScenarioLoadingStatus.Overloaded;
        }

        if (percent >= NearLimitPercent)
        {
            return ScenarioLoadingStatus.NearLimit;
        }

        if (percent < UnderLoadedPercent)
        {
            return ScenarioLoadingStatus.UnderLoaded;
        }

        return ScenarioLoadingStatus.Healthy;
    }
}
