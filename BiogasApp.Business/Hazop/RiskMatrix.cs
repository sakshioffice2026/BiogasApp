using BiogasApp.Database.Enums;

namespace BiogasApp.Business.Hazop;

public static class RiskMatrix
{
    public const int MinScale = 1;
    public const int MaxScale = 5;
    public const int MediumFrom = 8;
    public const int HighFrom = 15;

    public static int Clamp(int value) => Math.Clamp(value, MinScale, MaxScale);

    public static int Score(int severity, int likelihood) =>
        Clamp(severity) * Clamp(likelihood);

    public static RiskLevel LevelOf(int score) =>
        score >= HighFrom ? RiskLevel.High
        : score >= MediumFrom ? RiskLevel.Medium
        : RiskLevel.Low;

    public static RiskLevel Level(int severity, int likelihood) =>
        LevelOf(Score(severity, likelihood));

    public static string Label(RiskLevel level) => level switch
    {
        RiskLevel.High => "High",
        RiskLevel.Medium => "Medium",
        _ => "Low"
    };

    public static string SeverityLabel(int severity) => Clamp(severity) switch
    {
        1 => "Negligible",
        2 => "Minor",
        3 => "Moderate",
        4 => "Major",
        _ => "Catastrophic"
    };

    public static string LikelihoodLabel(int likelihood) => Clamp(likelihood) switch
    {
        1 => "Rare",
        2 => "Unlikely",
        3 => "Possible",
        4 => "Likely",
        _ => "Almost certain"
    };
}