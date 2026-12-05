using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;

namespace BiogasApp.Business.Hazop;

public class SafeguardContext
{
    public HazopNode Node { get; set; } = new();
    public List<PidLine> Lines { get; set; } = new();
    public List<PidInstrument> Instruments { get; set; } = new();
    public List<PidValve> Valves { get; set; } = new();
    public PidLine? OutletLine { get; set; }
}

public class SafeguardResult
{
    public List<string> Present { get; set; } = new();
    public bool IsMissing { get; set; }
    public string? MissingNote { get; set; }

    public string? PresentText => Present.Count > 0 ? string.Join(". ", Present) + "." : null;
}

public class SafeguardMatcher
{
    public const string Psv = "PSV";
    public const string NonReturnValve = "NonReturnValve";
    public const string VacuumBreaker = "VacuumBreaker";
    public const string FlowTransmitter = "FlowTransmitter";
    public const string PressureTransmitter = "PressureTransmitter";
    public const string TemperatureTransmitter = "TemperatureTransmitter";
    public const string LevelTransmitter = "LevelTransmitter";
    public const string GasAnalyser = "GasAnalyser";

    public SafeguardContext BuildContext(PidDiagram diagram, HazopNode node)
    {
        var ctx = new SafeguardContext { Node = node };

        if (node.PidEquipmentNodeId is not Guid equipmentId)
        {
            return ctx;
        }

        ctx.Lines = diagram.Lines
            .Where(l => l.FromNodeId == equipmentId || l.ToNodeId == equipmentId)
            .OrderBy(l => l.LineNo, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var lineIds = ctx.Lines.Select(l => l.Id).ToHashSet();

        ctx.OutletLine = ctx.Lines.FirstOrDefault(l => l.FromNodeId == equipmentId) ?? ctx.Lines.FirstOrDefault();

        ctx.Instruments = diagram.Instruments
            .Where(i => i.PidEquipmentNodeId == equipmentId
                || (i.PidLineId.HasValue && lineIds.Contains(i.PidLineId.Value)))
            .OrderBy(i => i.Tag, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ctx.Valves = diagram.Valves
            .Where(v => lineIds.Contains(v.PidLineId))
            .OrderBy(v => v.Tag, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ctx;
    }

    public SafeguardResult Match(SafeguardContext ctx, HazopRuleTemplate rule)
    {
        var result = new SafeguardResult();

        foreach (var instrument in ctx.Instruments.Where(i => IsInstrumentFor(rule.Parameter, i.InstrumentType)))
        {
            result.Present.Add(DescribeInstrument(instrument, rule));
        }

        var required = rule.RequiredSafeguardType;
        if (string.IsNullOrWhiteSpace(required))
        {
            return result;
        }

        switch (required)
        {
            case Psv:
                {
                    var psv = ctx.Valves.Where(v => v.ValveType == PidValveType.Relief && !IsVacuum(v)).ToList();
                    if (psv.Count > 0)
                    {
                        result.Present.AddRange(psv.Select(v => $"{v.Tag} relief valve"));
                    }
                    else
                    {
                        MarkMissing(result, $"No PSV on {ctx.Node.Tag}");
                    }
                    break;
                }
            case VacuumBreaker:
                {
                    var vb = ctx.Valves.Where(IsVacuum).ToList();
                    if (vb.Count > 0)
                    {
                        result.Present.AddRange(vb.Select(v => $"{v.Tag} vacuum breaker"));
                    }
                    else
                    {
                        MarkMissing(result, "No vacuum breaker");
                    }
                    break;
                }
            case NonReturnValve:
                {
                    var nrv = ctx.Valves.Where(v => v.ValveType == PidValveType.Check).ToList();
                    if (nrv.Count > 0)
                    {
                        result.Present.AddRange(nrv.Select(v => $"{v.Tag} non-return valve"));
                    }
                    else
                    {
                        var where = ctx.OutletLine?.LineNo ?? ctx.Node.Tag;
                        MarkMissing(result, $"No NRV on {where}");
                    }
                    break;
                }
            default:
                {
                    var type = InstrumentTypeOf(required);
                    if (type is PidInstrumentType t
                        && !ctx.Instruments.Any(i => i.InstrumentType == t
                            || (t == PidInstrumentType.LT && i.InstrumentType == PidInstrumentType.LS)))
                    {
                        MarkMissing(result, $"No {t} on {ctx.Node.Tag}");
                    }
                    break;
                }
        }

        return result;
    }

    private static void MarkMissing(SafeguardResult result, string note)
    {
        result.IsMissing = true;
        result.MissingNote = note;
        result.Present.Add(note);
    }

    private static bool IsVacuum(PidValve v) =>
        v.Notes != null && v.Notes.Contains("vacuum", StringComparison.OrdinalIgnoreCase);

    private static bool IsInstrumentFor(HazopParameter parameter, PidInstrumentType type) => parameter switch
    {
        HazopParameter.Flow => type == PidInstrumentType.FT,
        HazopParameter.Pressure => type == PidInstrumentType.PT,
        HazopParameter.Temperature => type == PidInstrumentType.TT,
        HazopParameter.Level => type == PidInstrumentType.LT || type == PidInstrumentType.LS,
        HazopParameter.Composition => type == PidInstrumentType.AT,
        _ => false
    };

    private static PidInstrumentType? InstrumentTypeOf(string required) => required switch
    {
        FlowTransmitter => PidInstrumentType.FT,
        PressureTransmitter => PidInstrumentType.PT,
        TemperatureTransmitter => PidInstrumentType.TT,
        LevelTransmitter => PidInstrumentType.LT,
        GasAnalyser => PidInstrumentType.AT,
        _ => null
    };

    private static string DescribeInstrument(PidInstrument i, HazopRuleTemplate rule)
    {
        var suffix = rule.GuideWord switch
        {
            GuideWord.More => " high alarm",
            GuideWord.Less => " low alarm",
            _ => string.Empty
        };

        return $"{i.Tag}{suffix}";
    }
}