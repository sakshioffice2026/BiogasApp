using System.Globalization;
using System.Text.RegularExpressions;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Engine.Drawing;
using BiogasApp.Epc.Model.DTOs;



namespace BiogasApp.Epc.Business.Drawing;

public static class EpcPfdBuilder
{
    public static EpcPfdModel Build(ProposalDto proposal, ProjectDto? project)
    {
        var model = new EpcPfdModel
        {
            DrawingNo = $"{proposal.ProposalNo}-PFD-01",
            Title = "PROCESS FLOW DIAGRAM",
            ProjectName = project?.Name ?? string.Empty,
            ClientName = project?.ClientName ?? string.Empty,
            PlantType = project is null ? PlantType.All : (PlantType)project.PlantType,
            RevisionNo = proposal.VersionNo
        };

        var paramsByTag = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in proposal.Equipment)
        {
            paramsByTag[item.TagNo] = item.Parameters ?? new Dictionary<string, decimal>();
        }

        var units = proposal.Equipment
            .GroupBy(e => e.SequenceNo)
            .OrderBy(g => g.Key)
            .Select(g => CreateNode(g.Key, g.OrderBy(x => x.TagNo, StringComparer.OrdinalIgnoreCase).ToList()))
            .ToList();

        if (units.Count == 0)
        {
            return model;
        }

        model.Nodes.AddRange(units);

        var dosing = units.Where(u => u.UnitType == UnitOperationType.ChemicalDosing).ToList();
        var sludgeUnits = units.Where(u => IsSludgeUnit(u.UnitType)).ToList();
        var main = units.Except(dosing).Except(sludgeUnits).ToList();

        if (main.Count == 0)
        {
            for (var i = 0; i < units.Count; i++)
            {
                units[i].Column = i;
                units[i].Row = 0;
            }

            return model;
        }

        for (var i = 0; i < main.Count; i++)
        {
            main[i].Column = i;
            main[i].Row = 0;
        }

        var dosingLinks = new List<(EpcPfdNode Dosing, EpcPfdNode Target)>();
        var dosingPerColumn = new Dictionary<int, int>();
        foreach (var d in dosing)
        {
            var target = main.FirstOrDefault(m => m.SequenceNo > d.SequenceNo) ?? main[^1];
            dosingPerColumn.TryGetValue(target.Column, out var count);
            dosingPerColumn[target.Column] = count + 1;
            d.Column = target.Column;
            d.Row = -(count + 1);
            dosingLinks.Add((d, target));
        }

        var sources = main.Where(m => IsSludgeSource(m.UnitType)).ToList();
        var thickener = sludgeUnits.FirstOrDefault(u => u.UnitType == UnitOperationType.SludgeThickener);
        var press = sludgeUnits.FirstOrDefault(u => u.UnitType == UnitOperationType.FilterPress);
        var baseColumn = sources.Count > 0 ? sources.Max(s => s.Column) : main[^1].Column;

        if (thickener is not null)
        {
            thickener.Column = baseColumn;
            thickener.Row = 1;
        }

        if (press is not null)
        {
            press.Column = thickener is not null ? baseColumn + 1 : baseColumn;
            press.Row = 1;
        }

        var equalization = main.FirstOrDefault(m => m.UnitType == UnitOperationType.Equalization) ?? main[0];

        var n = 0;
        void Add(EpcPfdNode? from, EpcPfdNode? to, EpcPfdStreamKind kind, string label, double? flow = null)
        {
            n++;
            model.Streams.Add(new EpcPfdStream
            {
                StreamNo = $"S-{n:00}",
                FromTag = from?.Tag,
                ToTag = to?.Tag,
                Kind = kind,
                Label = label,
                FlowM3PerDay = flow
            });
        }

        Add(null, main[0], EpcPfdStreamKind.Raw, "RAW WASTEWATER", main[0].FlowM3PerDay);

        for (var i = 0; i < main.Count; i++)
        {
            var node = main[i];
            var next = i + 1 < main.Count ? main[i + 1] : null;
            var nextIsZld = next is not null && IsZld(next.UnitType);
            var flow = node.FlowM3PerDay ?? next?.FlowM3PerDay;

            if (node.UnitType == UnitOperationType.ReverseOsmosis)
            {
                var permeate = ParamOf(paramsByTag, node.Tag, "PermeateM3PerDay");
                var reject = ParamOf(paramsByTag, node.Tag, "RejectM3PerDay");

                if (nextIsZld)
                {
                    Add(node, next, EpcPfdStreamKind.Reject, "RO REJECT", reject);
                    Add(node, null, EpcPfdStreamKind.Treated, "RO PERMEATE (TREATED WATER)", permeate);
                }
                else
                {
                    Add(node, next,
                        next is null ? EpcPfdStreamKind.Treated : EpcPfdStreamKind.Process,
                        next is null ? "TREATED WATER" : "RO PERMEATE",
                        permeate);
                    Add(node, null, EpcPfdStreamKind.Reject, "RO REJECT", reject);
                }
            }
            else if (node.UnitType == UnitOperationType.MultiEffectEvaporator)
            {
                Add(node, null, EpcPfdStreamKind.Treated, "CONDENSATE");
                Add(node, next, EpcPfdStreamKind.Brine, "CONCENTRATE");
            }
            else if (node.UnitType == UnitOperationType.AtfdCrystallizer)
            {
                Add(node, null, EpcPfdStreamKind.Cake, "DRY SOLIDS");
            }
            else if (next is not null)
            {
                Add(node, next, EpcPfdStreamKind.Process, string.Empty, flow);
            }
            else
            {
                Add(node, null, EpcPfdStreamKind.Treated, "TREATED WATER", flow);
            }
        }

        foreach (var (dose, target) in dosingLinks)
        {
            Add(dose, target, EpcPfdStreamKind.Chemical, "CHEMICAL");
        }

        var firstSludgeSink = thickener ?? press;

        foreach (var source in sources)
        {
            Add(source, firstSludgeSink, EpcPfdStreamKind.Sludge, "SLUDGE");
        }

        if (sources.Count == 0 && firstSludgeSink is not null)
        {
            Add(null, firstSludgeSink, EpcPfdStreamKind.Sludge, "SLUDGE FEED");
        }

        if (thickener is not null)
        {
            Add(thickener, press, EpcPfdStreamKind.Sludge, "THICKENED SLUDGE");
            Add(thickener, equalization, EpcPfdStreamKind.Recycle, "SUPERNATANT");
        }

        if (press is not null)
        {
            Add(press, null, EpcPfdStreamKind.Cake, "CAKE TO DISPOSAL");
            Add(press, equalization, EpcPfdStreamKind.Recycle, "FILTRATE");
        }

        return model;
    }

    private static EpcPfdNode CreateNode(int sequenceNo, List<EquipmentDto> items)
    {
        var first = items[0];
        var type = (UnitOperationType)first.UnitType;

        var node = new EpcPfdNode
        {
            Tag = first.TagNo,
            Name = SplitPascal(type.ToString()),
            UnitType = type,
            Shape = ShapeOf(type),
            SequenceNo = sequenceNo,
            FlowM3PerDay = FlowOf(items)
        };

        foreach (var item in items)
        {
            node.Notes.Add($"{item.TagNo} - {item.Description}");
        }

        var size = SizeNote(first.Parameters ?? new Dictionary<string, decimal>());
        if (size.Length > 0)
        {
            node.Notes.Add(size);
        }

        return node;
    }

    private static double? FlowOf(List<EquipmentDto> items)
    {
        foreach (var item in items)
        {
            var p = item.Parameters;
            if (p is null) continue;

            if (p.TryGetValue("FlowM3PerDay", out var perDay)) return (double)perDay;
            if (p.TryGetValue("FeedM3PerDay", out var feed)) return (double)feed;
            if (p.TryGetValue("FlowM3PerHour", out var perHour)) return (double)perHour * 24.0;
        }

        return null;
    }

    private static double? ParamOf(Dictionary<string, Dictionary<string, decimal>> byTag, string tag, string key)
    {
        if (byTag.TryGetValue(tag, out var p) && p.TryGetValue(key, out var v))
        {
            return (double)v;
        }

        return null;
    }

    private static string SizeNote(Dictionary<string, decimal> p)
    {
        var parts = new List<string>();

        if (p.TryGetValue("LengthM", out var length) && p.TryGetValue("WidthM", out var width))
        {
            parts.Add($"{Fmt(length)} x {Fmt(width)} m");
        }
        else if (p.TryGetValue("DiameterM", out var diameter))
        {
            parts.Add($"dia {Fmt(diameter)} m");
        }

        if (p.TryGetValue("VolumeM3", out var volume))
        {
            parts.Add($"{Fmt(volume)} m3");
        }

        return string.Join(", ", parts);
    }

    private static string Fmt(decimal value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z])(?=[A-Z])", " ");

    private static bool IsSludgeUnit(UnitOperationType type) =>
        type is UnitOperationType.SludgeThickener or UnitOperationType.FilterPress;

    private static bool IsSludgeSource(UnitOperationType type) =>
        type is UnitOperationType.PrimaryClarifier
            or UnitOperationType.SecondaryClarifier
            or UnitOperationType.DafApiSeparator;

    private static bool IsZld(UnitOperationType type) =>
        type is UnitOperationType.Softener
            or UnitOperationType.MultiEffectEvaporator
            or UnitOperationType.AtfdCrystallizer;

    private static EpcPfdShape ShapeOf(UnitOperationType type) => type switch
    {
        UnitOperationType.ScreenChamber => EpcPfdShape.Vessel,
        UnitOperationType.OilGreaseTrap => EpcPfdShape.Tank,
        UnitOperationType.Equalization => EpcPfdShape.Tank,
        UnitOperationType.ChemicalDosing => EpcPfdShape.DosingSkid,
        UnitOperationType.PrimaryClarifier => EpcPfdShape.Clarifier,
        UnitOperationType.SecondaryClarifier => EpcPfdShape.Clarifier,
        UnitOperationType.Aeration => EpcPfdShape.Tank,
        UnitOperationType.Mbbr => EpcPfdShape.Reactor,
        UnitOperationType.SludgeThickener => EpcPfdShape.Clarifier,
        UnitOperationType.FilterPress => EpcPfdShape.Filter,
        UnitOperationType.PressureSandFilter => EpcPfdShape.Filter,
        UnitOperationType.ActivatedCarbonFilter => EpcPfdShape.Filter,
        UnitOperationType.UltraFiltration => EpcPfdShape.Membrane,
        UnitOperationType.ReverseOsmosis => EpcPfdShape.Membrane,
        UnitOperationType.MultiEffectEvaporator => EpcPfdShape.Evaporator,
        UnitOperationType.AtfdCrystallizer => EpcPfdShape.Evaporator,
        UnitOperationType.PhNeutralization => EpcPfdShape.Tank,
        UnitOperationType.CoagulationFlocculation => EpcPfdShape.Tank,
        UnitOperationType.DafApiSeparator => EpcPfdShape.Tank,
        UnitOperationType.AnaerobicReactor => EpcPfdShape.Reactor,
        UnitOperationType.Disinfection => EpcPfdShape.Vessel,
        UnitOperationType.Softener => EpcPfdShape.Vessel,
        _ => EpcPfdShape.Tank
    };
}
