using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;

namespace BiogasApp.Business.Hazop;

public class HazopNodeBuilder
{
    public const string Digester = "Digester";
    public const string GasHolder = "GasHolder";
    public const string Pump = "Pump";
    public const string Compressor = "Compressor";
    public const string Scrubber = "Scrubber";
    public const string HeatExchanger = "HeatExchanger";
    public const string Upgrading = "Upgrading";

    /// <summary>
    /// Builds unsaved study nodes from a P&amp;ID loaded with Nodes and Lines.
    /// Valve and instrument symbols are not study nodes; they are matched as safeguards later.
    /// </summary>
    public List<HazopNode> Build(PidDiagram diagram)
    {
        var result = new List<HazopNode>();

        var equipment = diagram.Nodes
            .Where(n => n.SymbolType != PidSymbolType.Valve && n.SymbolType != PidSymbolType.Instrument)
            .OrderBy(n => n.StageNo)
            .ThenBy(n => n.InstanceNo)
            .ThenBy(n => n.Tag, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nodeNo = 0;
        foreach (var n in equipment)
        {
            var lines = diagram.Lines
                .Where(l => l.FromNodeId == n.Id || l.ToNodeId == n.Id)
                .OrderBy(l => l.LineNo, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var media = lines
                .Select(l => l.Medium)
                .Distinct()
                .Select(m => m.ToString())
                .ToList();

            nodeNo++;
            result.Add(new HazopNode
            {
                Id = Guid.NewGuid(),
                PidEquipmentNodeId = n.Id,
                NodeNo = nodeNo,
                SortOrder = nodeNo,
                Tag = n.Tag,
                Name = n.Name,
                EquipmentType = ResolveType(n),
                DesignIntent = $"{n.Name} ({n.Tag})",
                DesignConditions = media.Count > 0 ? "Medium: " + string.Join(", ", media) : null,
                LineNos = lines.Count > 0 ? string.Join(", ", lines.Select(l => l.LineNo)) : null
            });
        }

        return result;
    }

    public static string ResolveType(PidEquipmentNode node)
    {
        var text = ($"{node.Name} {node.Tag}").ToLowerInvariant();

        if (text.Contains("compress")) return Compressor;
        if (text.Contains("scrub") || text.Contains("desulph") || text.Contains("h2s")) return Scrubber;
        if (text.Contains("heat exch") || text.Contains("heater") || text.Contains("chiller")) return HeatExchanger;

        return node.SymbolType switch
        {
            PidSymbolType.Digester => Digester,
            PidSymbolType.GasHolder => GasHolder,
            PidSymbolType.Pump => Pump,
            PidSymbolType.Blower => Compressor,
            PidSymbolType.Membrane => Upgrading,
            _ => node.SymbolType.ToString()
        };
    }
}