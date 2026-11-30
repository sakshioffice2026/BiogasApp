using System.Text.RegularExpressions;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using PidInstrumentType = BiogasApp.Database.Enums.PidInstrumentType;
using PidMedium = BiogasApp.Database.Enums.PidMedium;
using PidSymbolType = BiogasApp.Database.Enums.PidSymbolType;
using PidTagService = BiogasApp.Business.Pid.PidTagService;
using PidValveType = BiogasApp.Database.Enums.PidValveType;

namespace BiogasApp.Epc.Business.Pid;

public static class EpcPidDiagramBuilder
{
    private const decimal ChemicalSizeMm = 25m;
    private const decimal AirSizeMm = 150m;
    private const decimal SludgeSizeMm = 80m;

    private sealed class Unit
    {
        public Unit(List<EquipmentDto> items)
        {
            Items = items;
            First = items[0];
            Type = (UnitOperationType)First.UnitType;
            Template = EpcPidTemplateBuilder.Get(Type);
        }

        public List<EquipmentDto> Items { get; }
        public EquipmentDto First { get; }
        public UnitOperationType Type { get; }
        public EpcPidUnitTemplate Template { get; }
        public int Stage { get; set; }
        public PidNode Node { get; set; } = null!;
        public PidNode? Pump { get; set; }
        public PidNode? Extra { get; set; }
        public PidNode Entry => Pump ?? Node;
        public PidLine? InLine { get; set; }
        public PidLine? OutLine { get; set; }
    }

    public static PidDiagram Build(
        long projectId,
        ProposalDto proposal,
        ProjectDto? project,
        string? createdBy = null)
    {
        var diagram = new PidDiagram
        {
            ProjectId = projectId,
            DrawingNo = $"{proposal.ProposalNo}-PID-01",
            Title = "PIPING AND INSTRUMENTATION DIAGRAM",
            RevisionNo = 1,
            Status = 1,
            CreatedBy = createdBy
        };

        var groups = proposal.Equipment
            .GroupBy(e => e.SequenceNo)
            .OrderBy(g => g.Key)
            .Select(g => g.OrderBy(x => x.TagNo, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

        if (groups.Count == 0) return diagram;

        var tagService = new PidTagService();
        var usedTags = new List<string?>(proposal.Equipment.Select(e => e.TagNo));
        var lineNos = new List<string?>();
        var valveTags = new List<string?>();
        var instrumentTags = new List<string?>();
        var pending = new Dictionary<PidLine, List<EpcPidValveSpec>>();

        var units = groups.Select(g => new Unit(g)).ToList();
        var dosing = units.Where(u => u.Type == UnitOperationType.ChemicalDosing).ToList();
        var sludge = units
            .Where(u => IsSludgeUnit(u.Type))
            .OrderBy(u => u.Type == UnitOperationType.FilterPress ? 1 : 0)
            .ToList();
        var main = units.Except(dosing).Except(sludge).ToList();

        if (main.Count == 0)
        {
            main = units;
            dosing = new List<Unit>();
            sludge = new List<Unit>();
        }

        // ---------- nodes ----------
        for (var k = 0; k < main.Count; k++)
        {
            main[k].Stage = 2 * k + 2;
            AddUnitNodes(main[k]);
        }

        foreach (var u in main)
        {
            AddExtraNode(u);
        }

        foreach (var d in dosing)
        {
            var target = main.FirstOrDefault(m => m.First.SequenceNo > d.First.SequenceNo) ?? main[^1];
            d.Stage = target.Stage;
            AddUnitNodes(d);
        }

        var sludgeStage = 2 * main.Count + 2;
        foreach (var s in sludge)
        {
            s.Stage = sludgeStage;
            sludgeStage += 2;
            AddUnitNodes(s);
        }

        // ---------- main train lines ----------
        for (var k = 0; k < main.Count; k++)
        {
            var u = main[k];
            PidLine? incoming = null;
            var pumpLineMedium = u.Template.InMedium;

            if (k > 0)
            {
                var prev = main[k - 1];
                var medium = prev.Template.SecondaryOutMedium == PidMedium.Brine && IsZld(u.Type)
                    ? PidMedium.Brine
                    : prev.Template.OutMedium;

                incoming = AddLine(prev.Node, u.Entry, medium);
                prev.OutLine = incoming;
                Queue(incoming, prev.Template.Valves.Where(v => !v.OnInlet));
                pumpLineMedium = (decimal)(int)medium;
            }

            if (u.Pump is not null)
            {
                u.InLine = AddLine(u.Pump, u.Node, (PidMedium)(int)pumpLineMedium);
            }
            else
            {
                u.InLine = incoming;
            }

            Queue(u.InLine, u.Template.Valves.Where(v => v.OnInlet));
        }

        // ---------- auxiliary lines ----------
        foreach (var u in main.Where(x => x.Extra is not null))
        {
            if (u.Template.HasBlower)
            {
                AddLine(u.Extra!, u.Node, PidMedium.Air);
            }
            else if (u.Template.SecondaryOutMedium == PidMedium.Biogas)
            {
                AddLine(u.Node, u.Extra!, PidMedium.Biogas);
            }
        }

        // ---------- chemical dosing lines ----------
        foreach (var d in dosing)
        {
            var target = main.FirstOrDefault(m => m.First.SequenceNo > d.First.SequenceNo) ?? main[^1];
            var line = AddLine(d.Node, target.Node, PidMedium.Chemical);
            d.OutLine = line;
            Queue(line, d.Template.Valves.Where(v => !v.OnInlet));
        }

        // ---------- sludge lines ----------
        var thickener = sludge.FirstOrDefault(u => u.Type == UnitOperationType.SludgeThickener);
        var press = sludge.FirstOrDefault(u => u.Type == UnitOperationType.FilterPress);
        var firstSink = thickener ?? press;
        var equalization = main.FirstOrDefault(m => m.Type == UnitOperationType.Equalization) ?? main[0];

        if (firstSink is not null)
        {
            foreach (var source in main.Where(m => m.Template.SecondaryOutMedium == PidMedium.Sludge))
            {
                var line = AddLine(source.Node, firstSink.Entry, PidMedium.Sludge);
                Queue(line, new[] { new EpcPidValveSpec(PidValveType.Ball, false) });
                firstSink.InLine ??= line;
            }
        }

        foreach (var s in sludge)
        {
            if (s.Pump is not null)
            {
                s.InLine = AddLine(s.Pump, s.Node, PidMedium.Sludge);
            }

            Queue(s.InLine, s.Template.Valves.Where(v => v.OnInlet));
        }

        if (thickener is not null && press is not null)
        {
            var line = AddLine(thickener.Node, press.Entry, PidMedium.Sludge);
            thickener.OutLine = line;
            Queue(line, thickener.Template.Valves.Where(v => !v.OnInlet));
        }

        if (thickener is not null)
        {
            AddLine(thickener.Node, equalization.Node, PidMedium.Water);
        }

        if (press is not null)
        {
            var filtrate = AddLine(press.Node, equalization.Node, PidMedium.Water);
            press.OutLine = filtrate;
            Queue(filtrate, press.Template.Valves.Where(v => !v.OnInlet));
        }

        // ---------- valves ----------
        foreach (var (line, specs) in pending)
        {
            for (var i = 0; i < specs.Count; i++)
            {
                var tag = tagService.NextValve(valveTags);
                valveTags.Add(tag);

                diagram.Valves.Add(new PidValve
                {
                    PidLine = line,
                    TagNo = tag,
                    ValveType = (int)specs[i].Type,
                    NominalSizeMm = specs[i].SizeMm ?? line.NominalSizeMm,
                    PositionOnLine = Math.Round((decimal)(i + 1) / (specs.Count + 1), 4),
                    IsNormallyOpen = specs[i].NormallyOpen
                });
            }
        }

        // ---------- instruments ----------
        foreach (var u in units.Where(x => x.Node is not null))
        {
            foreach (var spec in u.Template.Instruments)
            {
                var tag = tagService.NextInstrument(spec.Type, instrumentTags);
                instrumentTags.Add(tag);

                diagram.Instruments.Add(new PidInstrument
                {
                    PidNode = u.Node,
                    TagNo = tag,
                    InstrumentType = (int)spec.Type,
                    Service = spec.Service,
                    RangeMin = spec.RangeMin,
                    RangeMax = spec.RangeMax,
                    Unit = spec.Unit
                });
            }
        }

        return diagram;

        // ---------- local helpers ----------
        void AddUnitNodes(Unit u)
        {
            if (u.Template.HasFeedPump)
            {
                var (pumpTag, pumpItemId) = FindItem(u, "pump");
                pumpTag ??= tagService.Next("P", usedTags);
                usedTags.Add(pumpTag);

                u.Pump = new PidNode
                {
                    TagNo = pumpTag,
                    Name = "Feed Pump",
                    SymbolType = (int)PidSymbolType.Pump,
                    StageNo = u.Stage - 1,
                    EquipmentItemId = pumpItemId
                };
                diagram.Nodes.Add(u.Pump);
            }

            u.Node = new PidNode
            {
                TagNo = u.First.TagNo,
                Name = SplitPascal(u.Type.ToString()),
                SymbolType = (int)u.Template.Symbol,
                StageNo = u.Stage,
                EquipmentItemId = u.First.Id
            };
            diagram.Nodes.Add(u.Node);
        }

        void AddExtraNode(Unit u)
        {
            if (u.Template.HasBlower)
            {
                var (blowerTag, blowerItemId) = FindItem(u, "blower");
                blowerTag ??= tagService.Next("BL", usedTags);
                usedTags.Add(blowerTag);

                u.Extra = new PidNode
                {
                    TagNo = blowerTag,
                    Name = "Air Blower",
                    SymbolType = (int)PidSymbolType.Blower,
                    StageNo = u.Stage,
                    EquipmentItemId = blowerItemId
                };
                diagram.Nodes.Add(u.Extra);
            }
            else if (u.Template.SecondaryOutMedium == PidMedium.Biogas)
            {
                var flareTag = tagService.Next("FL", usedTags);
                usedTags.Add(flareTag);

                u.Extra = new PidNode
                {
                    TagNo = flareTag,
                    Name = "Flare",
                    SymbolType = (int)PidSymbolType.Flare,
                    StageNo = u.Stage
                };
                diagram.Nodes.Add(u.Extra);
            }
        }

        PidLine AddLine(PidNode from, PidNode to, PidMedium medium)
        {
            var size = SizeOf(medium);
            var lineNo = tagService.NextLineNo(medium, size, lineNos);
            lineNos.Add(lineNo);

            var line = new PidLine
            {
                LineNo = lineNo,
                FromNode = from,
                ToNode = to,
                Medium = (int)medium,
                NominalSizeMm = size
            };
            diagram.Lines.Add(line);
            return line;
        }

        void Queue(PidLine? line, IEnumerable<EpcPidValveSpec> specs)
        {
            if (line is null) return;

            if (!pending.TryGetValue(line, out var list))
            {
                list = new List<EpcPidValveSpec>();
                pending[line] = list;
            }

            list.AddRange(specs);
        }
    }

    private static (string? Tag, long? ItemId) FindItem(Unit unit, string keyword)
    {
        var item = unit.Items
            .Skip(1)
            .FirstOrDefault(x => x.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        return item is null ? (null, null) : (item.TagNo, item.Id);
    }

    private static decimal SizeOf(PidMedium medium) => medium switch
    {
        PidMedium.Chemical => ChemicalSizeMm,
        PidMedium.Air => AirSizeMm,
        PidMedium.Sludge => SludgeSizeMm,
        PidMedium.Brine => SludgeSizeMm,
        _ => EpcPidTemplateBuilder.DefaultLineSizeMm
    };

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z])(?=[A-Z])", " ");

    private static bool IsSludgeUnit(UnitOperationType type) =>
        type is UnitOperationType.SludgeThickener or UnitOperationType.FilterPress;

    private static bool IsZld(UnitOperationType type) =>
        type is UnitOperationType.Softener
            or UnitOperationType.MultiEffectEvaporator
            or UnitOperationType.AtfdCrystallizer;
}
