using System.Text.Json;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BioEntities = BiogasApp.Database.Entities;
using EpcPidDiagram = BiogasApp.Epc.Database.Entities.PidDiagram;
using EpcPidInstrument = BiogasApp.Epc.Database.Entities.PidInstrument;
using EpcPidLine = BiogasApp.Epc.Database.Entities.PidLine;
using EpcPidNode = BiogasApp.Epc.Database.Entities.PidNode;
using EpcPidValve = BiogasApp.Epc.Database.Entities.PidValve;

namespace BiogasApp.Epc.Business.Pid;

public sealed class EpcPidIdMap
{
    private readonly Dictionary<object, Guid> _ids = new(ReferenceEqualityComparer.Instance);

    public Dictionary<Guid, EpcPidNode> Nodes { get; } = new();

    public Dictionary<Guid, EpcPidLine> Lines { get; } = new();

    public Dictionary<Guid, EpcPidValve> Valves { get; } = new();

    public Dictionary<Guid, EpcPidInstrument> Instruments { get; } = new();

    public const int NodeKind = 0;

    public const int LineKind = 1;

    public const int ValveKind = 2;

    public const int InstrumentKind = 3;

    public static Guid IdFor(long id, int kind) =>
        id > 0 ? EpcIdCodec.Encode(id * 4 + kind) : Guid.NewGuid();

    public static long Decode(Guid value, int kind)
    {
        if (!EpcIdCodec.TryDecode(value, out var raw)) return 0;
        return (raw & 3) == kind ? raw >> 2 : 0;
    }

    internal Guid Register(EpcPidNode node)
    {
        var id = IdFor(node.Id, NodeKind);
        _ids[node] = id;
        Nodes[id] = node;
        return id;
    }

    internal Guid Register(EpcPidLine line)
    {
        var id = IdFor(line.Id, LineKind);
        _ids[line] = id;
        Lines[id] = line;
        return id;
    }

    internal Guid Register(EpcPidValve valve)
    {
        var id = IdFor(valve.Id, ValveKind);
        _ids[valve] = id;
        Valves[id] = valve;
        return id;
    }

    internal Guid Register(EpcPidInstrument instrument)
    {
        var id = IdFor(instrument.Id, InstrumentKind);
        _ids[instrument] = id;
        Instruments[id] = instrument;
        return id;
    }

    public Guid NodeId(EpcPidNode? navigation, long foreignKey)
    {
        if (navigation is not null && _ids.TryGetValue(navigation, out var id)) return id;
        if (foreignKey == 0) return Guid.Empty;

        var match = Nodes.FirstOrDefault(x => x.Value.Id == foreignKey);
        return match.Value is null ? Guid.Empty : match.Key;
    }

    public Guid LineId(EpcPidLine? navigation, long foreignKey)
    {
        if (navigation is not null && _ids.TryGetValue(navigation, out var id)) return id;
        if (foreignKey == 0) return Guid.Empty;

        var match = Lines.FirstOrDefault(x => x.Value.Id == foreignKey);
        return match.Value is null ? Guid.Empty : match.Key;
    }

    public Guid IdOf(EpcPidNode node) => _ids.TryGetValue(node, out var id) ? id : Guid.Empty;

    public Guid IdOf(EpcPidLine line) => _ids.TryGetValue(line, out var id) ? id : Guid.Empty;

    public Guid IdOf(EpcPidValve valve) => _ids.TryGetValue(valve, out var id) ? id : Guid.Empty;

    public Guid IdOf(EpcPidInstrument instrument) => _ids.TryGetValue(instrument, out var id) ? id : Guid.Empty;
}

public static class EpcPidMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static (BioEntities.PidDiagram Diagram, EpcPidIdMap Map) ToBiogas(EpcPidDiagram epc)
    {
        var map = new EpcPidIdMap();
        var bio = new BioEntities.PidDiagram
        {
            Id = Guid.NewGuid(),
            DrawingNo = epc.DrawingNo,
            Title = epc.Title,
            RevisionNo = epc.RevisionNo,
            Status = (PidApprovalStatus)epc.Status
        };

        foreach (var n in epc.Nodes)
        {
            bio.Nodes.Add(new BioEntities.PidEquipmentNode
            {
                Id = map.Register(n),
                PidDiagramId = bio.Id,
                Tag = n.TagNo,
                Name = n.Name,
                SymbolType = (PidSymbolType)n.SymbolType,
                StageNo = n.StageNo,
                InstanceNo = n.InstanceNo,
                X = n.X,
                Y = n.Y,
                RotationDeg = n.RotationDeg,
                IsLocked = n.IsLocked
            });
        }

        foreach (var l in epc.Lines)
        {
            bio.Lines.Add(new BioEntities.PidLine
            {
                Id = map.Register(l),
                PidDiagramId = bio.Id,
                LineNo = l.LineNo,
                FromNodeId = map.NodeId(l.FromNode, l.FromNodeId),
                ToNodeId = map.NodeId(l.ToNode, l.ToNodeId),
                Medium = (PidMedium)l.Medium,
                NominalSizeMm = l.NominalSizeMm,
                Material = l.Material,
                IsInsulated = l.IsInsulated,
                PointsJson = l.PointsJson,
                Notes = l.Notes
            });
        }

        foreach (var v in epc.Valves)
        {
            bio.Valves.Add(new BioEntities.PidValve
            {
                Id = map.Register(v),
                PidDiagramId = bio.Id,
                PidLineId = map.LineId(v.PidLine, v.PidLineId),
                Tag = v.TagNo,
                ValveType = (PidValveType)v.ValveType,
                NominalSizeMm = v.NominalSizeMm,
                PositionOnLine = v.PositionOnLine,
                X = v.X,
                Y = v.Y,
                RotationDeg = v.RotationDeg,
                IsNormallyOpen = v.IsNormallyOpen,
                Notes = v.Notes
            });
        }

        foreach (var i in epc.Instruments)
        {
            var lineId = map.LineId(i.PidLine, i.PidLineId ?? 0);
            var nodeId = map.NodeId(i.PidNode, i.PidNodeId ?? 0);

            bio.Instruments.Add(new BioEntities.PidInstrument
            {
                Id = map.Register(i),
                PidDiagramId = bio.Id,
                PidLineId = lineId == Guid.Empty ? null : lineId,
                PidEquipmentNodeId = nodeId == Guid.Empty ? null : nodeId,
                Tag = i.TagNo,
                InstrumentType = (PidInstrumentType)i.InstrumentType,
                Service = i.Service,
                RangeMin = i.RangeMin,
                RangeMax = i.RangeMax,
                Unit = i.Unit,
                X = i.X,
                Y = i.Y,
                Notes = i.Notes
            });
        }

        return (bio, map);
    }

    public static void ApplyLayout(BioEntities.PidDiagram laidOut, EpcPidIdMap map)
    {
        foreach (var n in laidOut.Nodes)
        {
            if (!map.Nodes.TryGetValue(n.Id, out var target)) continue;
            target.X = n.X;
            target.Y = n.Y;
            target.RotationDeg = n.RotationDeg;
        }

        foreach (var l in laidOut.Lines)
        {
            if (!map.Lines.TryGetValue(l.Id, out var target)) continue;
            target.PointsJson = l.PointsJson;
        }

        foreach (var v in laidOut.Valves)
        {
            if (!map.Valves.TryGetValue(v.Id, out var target)) continue;
            target.X = v.X;
            target.Y = v.Y;
            target.RotationDeg = v.RotationDeg;
        }

        foreach (var i in laidOut.Instruments)
        {
            if (!map.Instruments.TryGetValue(i.Id, out var target)) continue;
            target.X = i.X;
            target.Y = i.Y;
        }
    }

    public static PidDiagramDto ToDto(EpcPidDiagram epc, EpcPidIdMap map)
    {
        var dto = new PidDiagramDto
        {
            Id = EpcIdCodec.Encode(epc.Id),
            ProjectId = EpcIdCodec.Encode(epc.ProjectId),
            SimulationRunId = Guid.Empty,
            DrawingNo = epc.DrawingNo,
            Title = epc.Title,
            RevisionNo = epc.RevisionNo,
            Status = (PidApprovalStatus)epc.Status
        };

        foreach (var n in epc.Nodes)
        {
            dto.Nodes.Add(new PidNodeDto
            {
                Id = map.IdOf(n),
                Tag = n.TagNo,
                Name = n.Name,
                SymbolType = (PidSymbolType)n.SymbolType,
                StageNo = n.StageNo,
                InstanceNo = n.InstanceNo,
                X = n.X,
                Y = n.Y,
                RotationDeg = n.RotationDeg,
                IsLocked = n.IsLocked
            });
        }

        foreach (var l in epc.Lines)
        {
            dto.Lines.Add(new PidLineDto
            {
                Id = map.IdOf(l),
                LineNo = l.LineNo,
                FromNodeId = map.NodeId(l.FromNode, l.FromNodeId),
                ToNodeId = map.NodeId(l.ToNode, l.ToNodeId),
                Medium = (PidMedium)l.Medium,
                NominalSizeMm = l.NominalSizeMm,
                Material = l.Material,
                IsInsulated = l.IsInsulated,
                Points = ReadPoints(l.PointsJson),
                Notes = l.Notes
            });
        }

        foreach (var v in epc.Valves)
        {
            dto.Valves.Add(new PidValveDto
            {
                Id = map.IdOf(v),
                PidLineId = map.LineId(v.PidLine, v.PidLineId),
                Tag = v.TagNo,
                ValveType = (PidValveType)v.ValveType,
                NominalSizeMm = v.NominalSizeMm,
                PositionOnLine = v.PositionOnLine,
                X = v.X,
                Y = v.Y,
                RotationDeg = v.RotationDeg,
                IsNormallyOpen = v.IsNormallyOpen,
                Notes = v.Notes
            });
        }

        foreach (var i in epc.Instruments)
        {
            var lineId = map.LineId(i.PidLine, i.PidLineId ?? 0);
            var nodeId = map.NodeId(i.PidNode, i.PidNodeId ?? 0);

            dto.Instruments.Add(new PidInstrumentDto
            {
                Id = map.IdOf(i),
                PidLineId = lineId == Guid.Empty ? null : lineId,
                PidEquipmentNodeId = nodeId == Guid.Empty ? null : nodeId,
                Tag = i.TagNo,
                InstrumentType = (PidInstrumentType)i.InstrumentType,
                Service = i.Service,
                RangeMin = i.RangeMin,
                RangeMax = i.RangeMax,
                Unit = i.Unit,
                X = i.X,
                Y = i.Y,
                Notes = i.Notes
            });
        }

        return dto;
    }

    private static List<PidPointDto> ReadPoints(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            return JsonSerializer.Deserialize<List<PidPointDto>>(json, JsonOptions) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}
