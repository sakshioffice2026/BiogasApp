using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;

namespace BiogasApp.Business.Hazop;

public class GapAnalyzer
{
    public const string NoSafeguardNote = "No safeguard found on the P&ID";
    public const string AcceptedAction = "None. Accepted.";
    public const string ReviewAction = "Review adequacy of existing safeguards.";

    /// <summary>
    /// Flags a gap when the required safeguard is absent, or when a high-risk
    /// deviation has no safeguard at all. Sets the recommended action to match.
    /// </summary>
    public void Analyze(HazopDeviation deviation, SafeguardResult safeguards, string? ruleAction)
    {
        var highRisk = deviation.RiskLevel == RiskLevel.High;

        if (safeguards.IsMissing)
        {
            deviation.HasMissingSafeguard = true;
            deviation.MissingSafeguardNote = safeguards.MissingNote;
            deviation.RecommendedAction = !string.IsNullOrWhiteSpace(ruleAction)
                ? ruleAction
                : $"Provide safeguard. {safeguards.MissingNote}.";
            return;
        }

        if (highRisk && safeguards.Present.Count == 0)
        {
            deviation.HasMissingSafeguard = true;
            deviation.MissingSafeguardNote = NoSafeguardNote;
            deviation.RecommendedAction = !string.IsNullOrWhiteSpace(ruleAction)
                ? ruleAction
                : "Provide safeguard for this deviation.";
            return;
        }

        deviation.HasMissingSafeguard = false;
        deviation.MissingSafeguardNote = null;
        deviation.RecommendedAction = highRisk ? ReviewAction : AcceptedAction;
    }

    public HazopSummaryDto Summarize(IEnumerable<HazopNode> nodes)
    {
        var nodeList = nodes.ToList();
        var deviations = nodeList.SelectMany(n => n.Deviations).ToList();

        return new HazopSummaryDto
        {
            NodeCount = nodeList.Count,
            DeviationCount = deviations.Count,
            HighRiskCount = deviations.Count(d => d.RiskLevel == RiskLevel.High),
            MissingSafeguardCount = deviations.Count(d => d.HasMissingSafeguard),
            OpenActionCount = deviations
                .SelectMany(d => d.Actions)
                .Count(a => a.Status != HazopActionStatus.Closed)
        };
    }
}