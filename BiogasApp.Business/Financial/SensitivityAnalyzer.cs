using BiogasApp.Model.DTOs;

namespace BiogasApp.Business.Financial;

/// <summary>
/// One-at-a-time sensitivity analysis on top of <see cref="FinancialModel.Evaluate"/>.
/// Pure calculation: no database access, no side effects.
/// </summary>
public class SensitivityAnalyzer
{
    private sealed record Multipliers(
        double CbgPrice = 1.0,
        double FeedstockCost = 1.0,
        double GasYield = 1.0,
        double Capex = 1.0);

    public SensitivityResultDto Analyze(
        FinancialBaselineDto baseline,
        IReadOnlyList<SensitivityRangeDto> ranges)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(ranges);

        var baseMetrics = ToMetrics(Evaluate(baseline, new Multipliers()));

        var items = new List<SensitivityItemDto>();
        var best = new Multipliers();
        var worst = new Multipliers();

        foreach (var range in ranges)
        {
            if (range is null || !IsKnownKey(range.Key))
            {
                continue;
            }

            var lowPct = Math.Min(range.LowPercent, range.HighPercent);
            var highPct = Math.Max(range.LowPercent, range.HighPercent);
            var lowFactor = ToFactor(lowPct);
            var highFactor = ToFactor(highPct);

            var atLow = ToMetrics(Evaluate(baseline, Apply(new Multipliers(), range.Key, lowFactor)));
            var atHigh = ToMetrics(Evaluate(baseline, Apply(new Multipliers(), range.Key, highFactor)));

            items.Add(new SensitivityItemDto
            {
                Key = range.Key,
                Label = string.IsNullOrWhiteSpace(range.Label) ? range.Key : range.Label,
                LowPercent = lowPct,
                HighPercent = highPct,
                AtLow = atLow,
                AtHigh = atHigh,
                NpvSwing = Math.Round(Math.Abs(atHigh.Npv - atLow.Npv), 2),
                IrrSwing = atLow.IrrPercent.HasValue && atHigh.IrrPercent.HasValue
                    ? Math.Round(Math.Abs(atHigh.IrrPercent.Value - atLow.IrrPercent.Value), 2)
                    : null
            });

            // The favourable end of each range is whichever one gives the higher NPV.
            var highIsBetter = atHigh.Npv >= atLow.Npv;
            best = Apply(best, range.Key, highIsBetter ? highFactor : lowFactor);
            worst = Apply(worst, range.Key, highIsBetter ? lowFactor : highFactor);
        }

        return new SensitivityResultDto
        {
            Base = baseMetrics,
            Items = items.OrderByDescending(i => i.NpvSwing).ToList(),
            Cases = new List<SensitivityCaseDto>
            {
                new() { Name = "Best",  Metrics = ToMetrics(Evaluate(baseline, best)) },
                new() { Name = "Base",  Metrics = baseMetrics },
                new() { Name = "Worst", Metrics = ToMetrics(Evaluate(baseline, worst)) }
            }
        };
    }

    private static FinancialMetricsResult Evaluate(FinancialBaselineDto b, Multipliers m)
    {
        var capex = b.CapexTotal * m.Capex;

        // Maintenance is a percentage of CAPEX, so it moves together with CAPEX.
        var maintenance = capex * b.OmPercentOfCapexPerYear / 100.0;

        var opex =
            b.FeedstockCostPerYear * m.FeedstockCost +
            b.ElectricityCostPerYear +
            maintenance +
            b.LabourAndOverheadPerYear;

        var inputs = new FinancialInputs(
            CbgSellingPricePerKg: b.Inputs.CbgSellingPricePerKg * m.CbgPrice,
            FomSellingPricePerTon: b.Inputs.FomSellingPricePerTon,
            DiscountRatePercent: b.Inputs.DiscountRatePercent,
            ProjectLifeYears: b.Inputs.ProjectLifeYears,
            DebtRatioPercent: b.Inputs.DebtRatioPercent,
            InterestRatePercent: b.Inputs.InterestRatePercent);

        return FinancialModel.Evaluate(
            inputs,
            capexTotal: capex,
            opexAnnual: opex,
            netCbgKgDay: b.NetCbgKgDay * m.GasYield,
            fomTpd: b.FomTpd);
    }

    private static Multipliers Apply(Multipliers m, string key, double factor) => key switch
    {
        SensitivityKeys.CbgPrice => m with { CbgPrice = factor },
        SensitivityKeys.FeedstockCost => m with { FeedstockCost = factor },
        SensitivityKeys.GasYield => m with { GasYield = factor },
        SensitivityKeys.Capex => m with { Capex = factor },
        _ => m
    };

    private static bool IsKnownKey(string? key) =>
        key is SensitivityKeys.CbgPrice
            or SensitivityKeys.FeedstockCost
            or SensitivityKeys.GasYield
            or SensitivityKeys.Capex;

    private static double ToFactor(double percent) => Math.Max(0.0, 1.0 + percent / 100.0);

    private static SensitivityMetricsDto ToMetrics(FinancialMetricsResult r) => new()
    {
        Npv = Math.Round(r.Npv, 2),
        IrrPercent = r.IrrPercent.HasValue ? Math.Round(r.IrrPercent.Value, 2) : null,
        PaybackYears = r.PaybackPeriodYears.HasValue ? Math.Round(r.PaybackPeriodYears.Value, 2) : null,
        MinDscr = r.MinDscr.HasValue ? Math.Round(r.MinDscr.Value, 2) : null
    };
}