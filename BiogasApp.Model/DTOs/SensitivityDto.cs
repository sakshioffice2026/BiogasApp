namespace BiogasApp.Model.DTOs;

public static class SensitivityKeys
{
    public const string CbgPrice = "cbg_price";
    public const string FeedstockCost = "feedstock_cost";
    public const string GasYield = "gas_yield";
    public const string Capex = "capex";
}

/// <summary>Percent change applied to one input, relative to the base value (e.g. -15 and +15).</summary>
public class SensitivityRangeDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double LowPercent { get; set; }
    public double HighPercent { get; set; }
}

public class SensitivityRequestDto
{
    public Guid ProjectId { get; set; }
    public Guid? RunId { get; set; }

    /// <summary>Prices and financing assumptions entered on the Risk page.</summary>
    public FinancialInputsDto FinancialInputs { get; set; } = new();

    public List<SensitivityRangeDto> Ranges { get; set; } = new();

    public static List<SensitivityRangeDto> DefaultRanges() => new()
    {
        new() { Key = SensitivityKeys.CbgPrice,      Label = "CBG selling price", LowPercent = -15, HighPercent = 15 },
        new() { Key = SensitivityKeys.FeedstockCost, Label = "Feedstock cost",    LowPercent = -15, HighPercent = 15 },
        new() { Key = SensitivityKeys.GasYield,      Label = "Gas yield",         LowPercent = -10, HighPercent = 10 },
        new() { Key = SensitivityKeys.Capex,         Label = "CAPEX",             LowPercent = 0,   HighPercent = 25 }
    };
}

public class SensitivityMetricsDto
{
    public double Npv { get; set; }
    public double? IrrPercent { get; set; }
    public double? PaybackYears { get; set; }
    public double? MinDscr { get; set; }
}

public class SensitivityItemDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double LowPercent { get; set; }
    public double HighPercent { get; set; }

    /// <summary>Result when the input is moved to its low value.</summary>
    public SensitivityMetricsDto AtLow { get; set; } = new();

    /// <summary>Result when the input is moved to its high value.</summary>
    public SensitivityMetricsDto AtHigh { get; set; } = new();

    public double NpvSwing { get; set; }
    public double? IrrSwing { get; set; }
}

public class SensitivityCaseDto
{
    public string Name { get; set; } = string.Empty;
    public SensitivityMetricsDto Metrics { get; set; } = new();
}

public class SensitivityResultDto
{
    public SensitivityMetricsDto Base { get; set; } = new();

    /// <summary>Sorted by NpvSwing, largest first (tornado order).</summary>
    public List<SensitivityItemDto> Items { get; set; } = new();

    /// <summary>Best, Base and Worst cases.</summary>
    public List<SensitivityCaseDto> Cases { get; set; } = new();
}
