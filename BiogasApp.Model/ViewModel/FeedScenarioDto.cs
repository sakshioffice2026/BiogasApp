using System.Globalization;

namespace BiogasApp.Model.DTOs;

public class FeedScenarioDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int StartMonth { get; set; } = 1;
    public int EndMonth { get; set; } = 12;
    public int OperatingDays { get; set; } = 365;
    public decimal TargetSlurryTsPercent { get; set; } = 9m;
    public bool IsDesignCase { get; set; }
    public int SortOrder { get; set; }

    public List<FeedScenarioItemDto> Items { get; set; } = new();

    public decimal TotalFeedTpd => Items.Sum(i => i.DailyTonnageTpd);

    public string SeasonLabel
    {
        get
        {
            if (StartMonth == 1 && EndMonth == 12)
            {
                return "Year-round";
            }

            return $"{MonthName(StartMonth)} to {MonthName(EndMonth)}";
        }
    }

    private static string MonthName(int month)
    {
        var names = CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedMonthNames;
        return month is >= 1 and <= 12 ? names[month - 1] : "?";
    }
}

public class FeedScenarioItemDto
{
    public Guid FeedstockId { get; set; }
    public string FeedstockName { get; set; } = string.Empty;
    public decimal DailyTonnageTpd { get; set; }
    public decimal? CustomTsOverride { get; set; }
    public decimal? CustomVsOverride { get; set; }
}
