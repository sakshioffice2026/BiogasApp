using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;

namespace BiogasApp.Business.Hazop;

public class HazopDeviationGenerator
{
    private readonly SafeguardMatcher _matcher;
    private readonly GapAnalyzer _gapAnalyzer;

    public HazopDeviationGenerator(SafeguardMatcher matcher, GapAnalyzer gapAnalyzer)
    {
        _matcher = matcher;
        _gapAnalyzer = gapAnalyzer;
    }

    /// <summary>
    /// Applies the rule library to each node and adds unsaved deviations to node.Deviations.
    /// </summary>
    public void Generate(
        PidDiagram diagram,
        IEnumerable<HazopNode> nodes,
        IReadOnlyCollection<HazopRuleTemplate> rules,
        string? user)
    {
        var activeRules = rules.Where(r => r.IsActive).ToList();

        foreach (var node in nodes)
        {
            var ruleType = RuleTypeFor(node.EquipmentType);
            var nodeRules = activeRules
                .Where(r => string.Equals(r.EquipmentType, ruleType, StringComparison.OrdinalIgnoreCase))
                .OrderBy(r => r.SortOrder)
                .ToList();

            if (nodeRules.Count == 0)
            {
                continue;
            }

            var context = _matcher.BuildContext(diagram, node);
            var sortOrder = 0;

            foreach (var rule in nodeRules)
            {
                var severity = RiskMatrix.Clamp(rule.DefaultSeverity);
                var likelihood = RiskMatrix.Clamp(rule.DefaultLikelihood);
                var score = RiskMatrix.Score(severity, likelihood);

                var safeguards = _matcher.Match(context, rule);

                var deviation = new HazopDeviation
                {
                    Id = Guid.NewGuid(),
                    HazopNodeId = node.Id,
                    RuleTemplateId = rule.Id,
                    GuideWord = rule.GuideWord,
                    Parameter = rule.Parameter,
                    Deviation = DeviationText(rule.GuideWord, rule.Parameter),
                    Causes = rule.DefaultCauses,
                    Consequences = rule.DefaultConsequences,
                    Safeguards = safeguards.PresentText,
                    Severity = severity,
                    Likelihood = likelihood,
                    RiskScore = score,
                    RiskLevel = RiskMatrix.LevelOf(score),
                    IsGenerated = true,
                    IsReviewed = false,
                    SortOrder = ++sortOrder,
                    CreatedBy = user,
                    CreatedAt = DateTime.UtcNow
                };

                _gapAnalyzer.Analyze(deviation, safeguards, rule.RecommendedAction);
                node.Deviations.Add(deviation);
            }
        }
    }

    public static string DeviationText(GuideWord guideWord, HazopParameter parameter)
    {
        var word = guideWord == GuideWord.OtherThan ? "Other than" : guideWord.ToString();
        return $"{word} {parameter.ToString().ToLowerInvariant()}";
    }

    private static string RuleTypeFor(string equipmentType) =>
        string.Equals(equipmentType, HazopNodeBuilder.Upgrading, StringComparison.OrdinalIgnoreCase)
            ? HazopNodeBuilder.Scrubber
            : equipmentType;
}