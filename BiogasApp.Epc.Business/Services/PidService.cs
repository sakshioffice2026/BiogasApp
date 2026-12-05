using System.Text.Json;
using System.Text.RegularExpressions;
using BiogasApp.Business.Pid;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
using BiogasApp.Epc.Repositories.Contracts;
using BiogasApp.Model.DTOs;
using IArtifactStorage = BiogasApp.Repositories.Contracts.IArtifactStorage;
using PidInstrumentType = BiogasApp.Database.Enums.PidInstrumentType;
using PidMedium = BiogasApp.Database.Enums.PidMedium;
using PidSymbolType = BiogasApp.Database.Enums.PidSymbolType;
using PidValveType = BiogasApp.Database.Enums.PidValveType;

namespace BiogasApp.Epc.Business.Pid;

public class PidService : IPidService
{
    private const byte StatusDraft = 1;
    private const byte StatusApproved = 3;
    private const byte StatusSuperseded = 5;

    private static readonly decimal[] StandardDn =
        { 25, 40, 50, 80, 100, 150, 200, 250, 300, 400, 500, 600, 800, 1000 };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPidRepository _pids;
    private readonly IDrawingRepository _drawings;
    private readonly IProposalService _proposals;
    private readonly IProjectService _projects;
    private readonly IArtifactStorage _storage;
    private readonly PidTagService _tags = new();

    public PidService(
        IPidRepository pids,
        IDrawingRepository drawings,
        IProposalService proposals,
        IProjectService projects,
        IArtifactStorage storage)
    {
        _pids = pids;
        _drawings = drawings;
        _proposals = proposals;
        _projects = projects;
        _storage = storage;
    }

    public async Task<IReadOnlyList<PidDiagramSummaryDto>> GetVersionsAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var diagrams = await _pids.GetByProjectAsync(projectId, cancellationToken);
        return diagrams.Select(ToSummary).ToList();
    }

    public async Task<PidDiagramSummaryDto?> GetLatestSummaryAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var diagram = await _pids.GetLatestAsync(projectId, cancellationToken);
        return diagram is null ? null : ToSummary(diagram);
    }

    public async Task<PidDiagramDto?> GetAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
    {
        var diagram = await _pids.GetWithDetailsAsync(pidDiagramId, cancellationToken);
        if (diagram is null) return null;

        var (_, map) = EpcPidMapper.ToBiogas(diagram);
        return EpcPidMapper.ToDto(diagram, map);
    }

    public async Task<PidDiagramSummaryDto> GenerateAsync(
        long projectId,
        string? createdBy = null,
        CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken)
            ?? throw new InvalidOperationException($"Project {projectId} was not found.");

        var calculations = await _proposals.GetByProjectAsync(projectId, cancellationToken);
        var latest = calculations
            .OrderByDescending(x => x.VersionNo)
            .ThenByDescending(x => x.Id)
            .FirstOrDefault();

        ProposalDto? proposal = latest is null
            ? null
            : await _proposals.GetByIdAsync(latest.Id, cancellationToken);

        if (proposal is null || proposal.Equipment.Count == 0)
        {
            proposal = await _proposals.CalculateAsync(projectId, cancellationToken);
        }

        if (proposal.Equipment.Count == 0)
        {
            throw new InvalidOperationException("The project has no calculated equipment. Add wastewater streams to the project and try again.");
        }

        var existing = await _pids.GetByProjectAsync(projectId, cancellationToken);
        var revisionNo = (existing.Count == 0 ? 0 : existing.Max(x => x.RevisionNo)) + 1;

        var diagram = BuildDiagram(projectId, project, proposal, revisionNo, createdBy);

        var (laidOut, map) = EpcPidMapper.ToBiogas(diagram);
        new PidAutoLayoutService().Apply(laidOut);
        EpcPidMapper.ApplyLayout(laidOut, map);

        diagram.Revisions.Add(new PidRevision
        {
            RevisionNo = 1,
            Status = StatusDraft,
            Remarks = "Generated from project equipment",
            SnapshotJson = JsonSerializer.Serialize(EpcPidMapper.ToDto(diagram, map), JsonOptions),
            ChangedBy = createdBy
        });

        foreach (var old in existing.Where(x => x.Status != StatusSuperseded))
        {
            old.Status = StatusSuperseded;
            _pids.Update(old);
        }

        await _pids.AddAsync(diagram, cancellationToken);
        await _pids.SaveChangesAsync(cancellationToken);

        return ToSummary(diagram);
    }

    public async Task<PidDiagramSummaryDto> ApproveAsync(
        long pidDiagramId,
        string? approvedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var diagram = await _pids.GetForUpdateAsync(pidDiagramId, cancellationToken)
            ?? throw new InvalidOperationException("The P&ID was not found.");

        if (diagram.Status == StatusSuperseded)
        {
            throw new InvalidOperationException("A superseded P&ID cannot be approved.");
        }

        var nextRevisionNo = await _pids.GetNextRevisionNoAsync(pidDiagramId, cancellationToken);

        diagram.Status = StatusApproved;
        diagram.ApprovedBy = approvedBy;
        diagram.ApprovedAt = DateTime.UtcNow;
        _pids.Update(diagram);

        await _pids.AddRevisionAsync(new PidRevision
        {
            PidDiagramId = pidDiagramId,
            RevisionNo = nextRevisionNo,
            Status = StatusApproved,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? "Approved" : remarks,
            ChangedBy = approvedBy
        }, cancellationToken);

        await _pids.SaveChangesAsync(cancellationToken);

        return ToSummary(diagram);
    }

    public async Task<DrawingFileDto> ExportDxfAsync(
        long pidDiagramId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default)
    {
        var (diagram, project, dto) = await LoadForExportAsync(pidDiagramId, cancellationToken);

        var bytes = PidDxfWriter.Write(dto, project.Name, DateTime.UtcNow);
        var fileName = $"{SafeName(project.ProjectCode)}-PID-R{diagram.RevisionNo}.dxf";

        string filePath;
        using (var stream = new MemoryStream(bytes))
        {
            filePath = await _storage.SaveAsync(ProjectFolderId(diagram.ProjectId), fileName, stream, cancellationToken);
        }

        var registered = await _drawings.GetByProjectAsync(diagram.ProjectId, DrawingType.PandId, cancellationToken);
        if (!registered.Any(x => string.Equals(x.FileName, fileName, StringComparison.OrdinalIgnoreCase)))
        {
            var record = new DrawingRecord
            {
                ProjectId = diagram.ProjectId,
                DrawingType = DrawingType.PandId,
                DrawingNo = diagram.DrawingNo,
                Title = diagram.Title,
                RevisionNo = diagram.RevisionNo,
                Status = diagram.Status,
                FileName = fileName,
                FilePath = filePath,
                GeneratedBy = generatedBy
            };

            await _drawings.AddAsync(record, cancellationToken);
            await _drawings.SaveChangesAsync(cancellationToken);
            await _drawings.SupersedePreviousAsync(diagram.ProjectId, DrawingType.PandId, record.Id, cancellationToken);
        }

        return new DrawingFileDto
        {
            FileName = fileName,
            ContentType = "application/dxf",
            Content = bytes
        };
    }

    public async Task<DrawingFileDto> ExportPdfAsync(
        long pidDiagramId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default)
    {
        var (diagram, project, dto) = await LoadForExportAsync(pidDiagramId, cancellationToken);

        var bytes = PidPdfWriter.Write(dto, project.Name, DateTime.UtcNow);

        return new DrawingFileDto
        {
            FileName = $"{SafeName(project.ProjectCode)}-PID-R{diagram.RevisionNo}.pdf",
            ContentType = "application/pdf",
            Content = bytes
        };
    }

    private async Task<(PidDiagram Diagram, ProjectDto Project, PidDiagramDto Dto)> LoadForExportAsync(
        long pidDiagramId,
        CancellationToken cancellationToken)
    {
        var diagram = await _pids.GetWithDetailsAsync(pidDiagramId, cancellationToken)
            ?? throw new InvalidOperationException("The P&ID was not found.");

        var project = await _projects.GetByIdAsync(diagram.ProjectId, cancellationToken)
            ?? throw new InvalidOperationException($"Project {diagram.ProjectId} was not found.");

        var (_, map) = EpcPidMapper.ToBiogas(diagram);
        var dto = EpcPidMapper.ToDto(diagram, map);

        return (diagram, project, dto);
    }

    public async Task<IReadOnlyList<EpcPidRevisionItem>> GetRevisionsAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
    {
        var revisions = await _pids.GetRevisionsAsync(pidDiagramId, cancellationToken);

        return revisions
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new EpcPidRevisionItem
            {
                Id = x.Id,
                RevisionNo = x.RevisionNo,
                StatusName = StatusNameOf(x.Status),
                Remarks = x.Remarks,
                ChangedBy = x.ChangedBy,
                ChangedAt = x.CreatedAt
            })
            .ToList();
    }

    public async Task<PidDiagramDto?> SaveAsync(
        PidDiagramDto dto,
        string? changedBy = null,
        CancellationToken cancellationToken = default)
    {
        var diagramId = EpcIdCodec.Decode(dto.Id);
        if (diagramId == 0) return null;

        var diagram = await _pids.GetForUpdateAsync(diagramId, cancellationToken);
        if (diagram is null) return null;

        if (diagram.Status == StatusApproved || diagram.Status == StatusSuperseded)
        {
            throw new InvalidOperationException("This P&ID is read-only. Create a new revision to edit it.");
        }

        if (!string.IsNullOrWhiteSpace(dto.Title)) diagram.Title = dto.Title.Trim();
        diagram.UpdatedAt = DateTime.UtcNow;

        var existingNodes = diagram.Nodes.ToDictionary(x => x.Id);
        var nodes = new Dictionary<Guid, PidNode>();
        foreach (var nd in dto.Nodes)
        {
            var key = nd.Id == Guid.Empty ? Guid.NewGuid() : nd.Id;
            if (nodes.ContainsKey(key)) continue;

            PidNode? node = null;
            var rowId = EpcPidIdMap.Decode(nd.Id, EpcPidIdMap.NodeKind);
            if (rowId > 0) existingNodes.TryGetValue(rowId, out node);

            if (node is null)
            {
                node = new PidNode { PidDiagramId = diagram.Id };
                diagram.Nodes.Add(node);
            }

            node.TagNo = nd.Tag;
            node.Name = nd.Name;
            node.SymbolType = (int)nd.SymbolType;
            node.StageNo = nd.StageNo;
            node.InstanceNo = nd.InstanceNo;
            node.X = nd.X;
            node.Y = nd.Y;
            node.RotationDeg = nd.RotationDeg;
            node.IsLocked = nd.IsLocked;
            nodes[key] = node;
        }

        var existingLines = diagram.Lines.ToDictionary(x => x.Id);
        var lines = new Dictionary<Guid, PidLine>();
        foreach (var ld in dto.Lines)
        {
            if (!nodes.TryGetValue(ld.FromNodeId, out var fromNode)) continue;
            if (!nodes.TryGetValue(ld.ToNodeId, out var toNode)) continue;

            var key = ld.Id == Guid.Empty ? Guid.NewGuid() : ld.Id;
            if (lines.ContainsKey(key)) continue;

            PidLine? line = null;
            var rowId = EpcPidIdMap.Decode(ld.Id, EpcPidIdMap.LineKind);
            if (rowId > 0) existingLines.TryGetValue(rowId, out line);

            if (line is null)
            {
                line = new PidLine { PidDiagramId = diagram.Id };
                diagram.Lines.Add(line);
            }

            line.LineNo = ld.LineNo;
            line.FromNode = fromNode;
            line.ToNode = toNode;
            line.Medium = (int)ld.Medium;
            line.NominalSizeMm = ld.NominalSizeMm;
            line.Material = ld.Material;
            line.IsInsulated = ld.IsInsulated;
            line.PointsJson = JsonSerializer.Serialize(ld.Points ?? new List<PidPointDto>(), JsonOptions);
            line.Notes = ld.Notes;
            lines[key] = line;
        }

        var existingValves = diagram.Valves.ToDictionary(x => x.Id);
        var valves = new HashSet<PidValve>();
        foreach (var vd in dto.Valves)
        {
            if (!lines.TryGetValue(vd.PidLineId, out var line)) continue;

            PidValve? valve = null;
            var rowId = EpcPidIdMap.Decode(vd.Id, EpcPidIdMap.ValveKind);
            if (rowId > 0) existingValves.TryGetValue(rowId, out valve);

            if (valve is null)
            {
                valve = new PidValve { PidDiagramId = diagram.Id };
                diagram.Valves.Add(valve);
            }

            valve.PidLine = line;
            valve.TagNo = vd.Tag;
            valve.ValveType = (int)vd.ValveType;
            valve.NominalSizeMm = vd.NominalSizeMm;
            valve.PositionOnLine = vd.PositionOnLine;
            valve.X = vd.X;
            valve.Y = vd.Y;
            valve.RotationDeg = vd.RotationDeg;
            valve.IsNormallyOpen = vd.IsNormallyOpen;
            valve.Notes = vd.Notes;
            valves.Add(valve);
        }

        var existingInstruments = diagram.Instruments.ToDictionary(x => x.Id);
        var instruments = new HashSet<PidInstrument>();
        foreach (var idto in dto.Instruments)
        {
            PidInstrument? instrument = null;
            var rowId = EpcPidIdMap.Decode(idto.Id, EpcPidIdMap.InstrumentKind);
            if (rowId > 0) existingInstruments.TryGetValue(rowId, out instrument);

            if (instrument is null)
            {
                instrument = new PidInstrument { PidDiagramId = diagram.Id };
                diagram.Instruments.Add(instrument);
            }

            PidLine? line = null;
            if (idto.PidLineId.HasValue) lines.TryGetValue(idto.PidLineId.Value, out line);

            PidNode? node = null;
            if (idto.PidEquipmentNodeId.HasValue) nodes.TryGetValue(idto.PidEquipmentNodeId.Value, out node);

            instrument.PidLine = line;
            instrument.PidNode = node;
            instrument.TagNo = idto.Tag;
            instrument.InstrumentType = (int)idto.InstrumentType;
            instrument.Service = idto.Service;
            instrument.RangeMin = idto.RangeMin;
            instrument.RangeMax = idto.RangeMax;
            instrument.Unit = idto.Unit;
            instrument.X = idto.X;
            instrument.Y = idto.Y;
            instrument.Notes = idto.Notes;
            instruments.Add(instrument);
        }

        var keptNodes = nodes.Values.ToHashSet();
        var keptLines = lines.Values.ToHashSet();

        foreach (var stale in diagram.Instruments.Where(x => !instruments.Contains(x)).ToList()) diagram.Instruments.Remove(stale);
        foreach (var stale in diagram.Valves.Where(x => !valves.Contains(x)).ToList()) diagram.Valves.Remove(stale);
        foreach (var stale in diagram.Lines.Where(x => !keptLines.Contains(x)).ToList()) diagram.Lines.Remove(stale);
        foreach (var stale in diagram.Nodes.Where(x => !keptNodes.Contains(x)).ToList()) diagram.Nodes.Remove(stale);

        await _pids.SaveChangesAsync(cancellationToken);

        return await GetAsync(diagram.Id, cancellationToken);
    }

    public async Task<bool> ChangeStatusAsync(
        long pidDiagramId,
        byte status,
        string? changedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        if (status < StatusDraft || status > StatusSuperseded)
        {
            throw new InvalidOperationException("Unknown P&ID status.");
        }

        var diagram = await _pids.GetForUpdateAsync(pidDiagramId, cancellationToken);
        if (diagram is null) return false;

        var (_, map) = EpcPidMapper.ToBiogas(diagram);
        var snapshot = EpcPidMapper.ToDto(diagram, map);
        snapshot.Status = (BiogasApp.Database.Enums.PidApprovalStatus)status;

        diagram.Status = status;
        diagram.UpdatedAt = DateTime.UtcNow;
        diagram.ApprovedBy = status == StatusApproved ? changedBy : null;
        diagram.ApprovedAt = status == StatusApproved ? DateTime.UtcNow : null;

        diagram.Revisions.Add(new PidRevision
        {
            PidDiagramId = diagram.Id,
            RevisionNo = diagram.RevisionNo,
            Status = status,
            Remarks = remarks,
            SnapshotJson = JsonSerializer.Serialize(snapshot, JsonOptions),
            ChangedBy = changedBy
        });

        await _pids.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CreateRevisionAsync(
        long pidDiagramId,
        string? changedBy = null,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var diagram = await _pids.GetForUpdateAsync(pidDiagramId, cancellationToken);
        if (diagram is null) return false;

        var siblings = await _pids.GetByProjectAsync(diagram.ProjectId, cancellationToken);
        diagram.RevisionNo = siblings.Select(x => x.RevisionNo).DefaultIfEmpty(diagram.RevisionNo).Max() + 1;
        diagram.Status = StatusDraft;
        diagram.ApprovedBy = null;
        diagram.ApprovedAt = null;
        diagram.UpdatedAt = DateTime.UtcNow;

        var (_, map) = EpcPidMapper.ToBiogas(diagram);
        var snapshot = EpcPidMapper.ToDto(diagram, map);

        diagram.Revisions.Add(new PidRevision
        {
            PidDiagramId = diagram.Id,
            RevisionNo = diagram.RevisionNo,
            Status = StatusDraft,
            Remarks = remarks,
            SnapshotJson = JsonSerializer.Serialize(snapshot, JsonOptions),
            ChangedBy = changedBy
        });

        await _pids.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string StatusNameOf(byte status) => status switch
    {
        1 => "Draft",
        2 => "In Review",
        3 => "Approved",
        4 => "Rejected",
        5 => "Superseded",
        _ => "Unknown"
    };

    private sealed class UnitBuild
    {
        public UnitBuild(
            EquipmentDto primary,
            UnitOperationType type,
            EpcPidUnitTemplate template,
            string name,
            double? flow)
        {
            Primary = primary;
            Type = type;
            Template = template;
            Name = name;
            Flow = flow;
        }

        public EquipmentDto Primary { get; }

        public UnitOperationType Type { get; }

        public EpcPidUnitTemplate Template { get; }

        public string Name { get; }

        public double? Flow { get; }

        public int Stage { get; set; }

        public PidNode Node { get; set; } = null!;

        public PidNode? Pump { get; set; }

        public PidNode? Blower { get; set; }

        public PidNode Entry => Pump ?? Node;

        public UnitBuild? Target { get; set; }

        public PidLine? PumpLine { get; set; }

        public PidLine? OutletLine { get; set; }

        public List<PidLine> InletLines { get; } = new();
    }

    private PidDiagram BuildDiagram(
        long projectId,
        ProjectDto project,
        ProposalDto proposal,
        int revisionNo,
        string? createdBy)
    {
        var diagram = new PidDiagram
        {
            ProjectId = projectId,
            DrawingNo = $"{project.ProjectCode}-PID-01",
            Title = "PIPING AND INSTRUMENTATION DIAGRAM",
            RevisionNo = revisionNo,
            Status = StatusDraft,
            CreatedBy = createdBy
        };

        var units = proposal.Equipment
            .GroupBy(e => e.SequenceNo)
            .OrderBy(g => g.Key)
            .Select(g => NewUnit(g.OrderBy(x => x.TagNo, StringComparer.OrdinalIgnoreCase).ToList()))
            .ToList();

        var tags = new List<string>(proposal.Equipment.Select(e => e.TagNo));
        var lineNos = new List<string>();
        var placed = new List<(PidNode Node, int Rank)>();

        var dosing = units.Where(u => u.Type == UnitOperationType.ChemicalDosing).ToList();
        var sludge = units
            .Where(u => u.Type is UnitOperationType.SludgeThickener or UnitOperationType.FilterPress)
            .ToList();
        var main = units.Except(dosing).Except(sludge).ToList();

        if (main.Count == 0)
        {
            main = units.ToList();
            dosing.Clear();
            sludge.Clear();
        }

        string Take(string prefix)
        {
            var tag = _tags.Next(prefix, tags);
            tags.Add(tag);
            return tag;
        }

        PidNode AddNode(PidNode node, int rank)
        {
            placed.Add((node, rank));
            return node;
        }

        PidNode UnitNode(UnitBuild u, int stage) => new()
        {
            EquipmentItemId = u.Primary.Id,
            TagNo = u.Primary.TagNo,
            Name = u.Name,
            SymbolType = (int)u.Template.Symbol,
            StageNo = stage,
            InstanceNo = 1
        };

        PidNode PumpNode(UnitBuild u, int stage) => new()
        {
            TagNo = Take("P"),
            Name = $"{u.Name} Pump",
            SymbolType = (int)PidSymbolType.Pump,
            StageNo = stage,
            InstanceNo = 1
        };

        PidNode BlowerNode(UnitBuild u, int stage) => new()
        {
            TagNo = Take("BL"),
            Name = $"{u.Name} Blower",
            SymbolType = (int)PidSymbolType.Blower,
            StageNo = stage,
            InstanceNo = 1
        };

        PidLine Link(PidNode from, PidNode to, PidMedium medium, double? flow, string? notes = null)
        {
            var size = SelectDn(flow, medium);
            var lineNo = _tags.NextLineNo(medium, size, lineNos);
            lineNos.Add(lineNo);

            var line = new PidLine
            {
                LineNo = lineNo,
                FromNode = from,
                ToNode = to,
                Medium = (int)medium,
                NominalSizeMm = size,
                Material = MaterialOf(medium),
                IsInsulated = false,
                PointsJson = "[]",
                Notes = notes
            };

            diagram.Lines.Add(line);
            return line;
        }

        var stage = 0;
        foreach (var m in main)
        {
            if (m.Template.HasFeedPump)
            {
                stage++;
                m.Pump = AddNode(PumpNode(m, stage), 0);
            }

            stage++;
            m.Stage = stage;
            m.Node = AddNode(UnitNode(m, stage), 0);

            if (m.Template.HasBlower)
            {
                m.Blower = AddNode(BlowerNode(m, stage), 2);
            }
        }

        var sources = main
            .Where(m => m.Type is UnitOperationType.PrimaryClarifier
                or UnitOperationType.SecondaryClarifier
                or UnitOperationType.DafApiSeparator)
            .ToList();

        var thickener = sludge.FirstOrDefault(u => u.Type == UnitOperationType.SludgeThickener);
        var press = sludge.FirstOrDefault(u => u.Type == UnitOperationType.FilterPress);
        var baseStage = sources.Count > 0 ? sources.Max(s => s.Stage) : main[^1].Stage;

        void PlaceSludge(UnitBuild u)
        {
            if (u.Template.HasFeedPump)
            {
                u.Pump = AddNode(PumpNode(u, u.Stage), 1);
            }

            u.Node = AddNode(UnitNode(u, u.Stage), 1);
        }

        if (thickener is not null)
        {
            thickener.Stage = baseStage;
            PlaceSludge(thickener);
        }

        if (press is not null)
        {
            press.Stage = thickener is not null ? baseStage + 1 : baseStage;
            PlaceSludge(press);
        }

        foreach (var d in dosing)
        {
            var target = main.FirstOrDefault(m => m.Primary.SequenceNo > d.Primary.SequenceNo) ?? main[^1];
            var entryStage = target.Pump?.StageNo ?? target.Stage;

            d.Target = target;
            d.Stage = entryStage > 1 ? entryStage - 1 : entryStage;
            d.Node = AddNode(UnitNode(d, d.Stage), 3);
        }

        foreach (var p in placed.OrderBy(x => x.Node.StageNo).ThenBy(x => x.Rank))
        {
            diagram.Nodes.Add(p.Node);
        }

        for (var i = 0; i < main.Count; i++)
        {
            var m = main[i];

            if (m.Pump is not null)
            {
                m.PumpLine = Link(m.Pump, m.Node, m.Template.InMedium, m.Flow);
            }

            if (m.Blower is not null)
            {
                Link(m.Blower, m.Node, PidMedium.Air, null);
            }

            if (i + 1 >= main.Count) continue;

            var next = main[i + 1];
            var line = Link(m.Node, next.Entry, OutletMedium(m, next), m.Flow ?? next.Flow);
            m.OutletLine = line;
            next.InletLines.Add(line);
        }

        foreach (var d in dosing)
        {
            d.OutletLine = Link(d.Node, d.Target!.Entry, PidMedium.Chemical, null);
        }

        var firstSink = thickener ?? press;
        if (firstSink is not null)
        {
            foreach (var source in sources)
            {
                var line = Link(source.Node, firstSink.Entry, PidMedium.Sludge, null);
                firstSink.InletLines.Add(line);
            }
        }

        if (thickener is not null && press is not null)
        {
            var line = Link(thickener.Node, press.Entry, PidMedium.Sludge, null);
            thickener.OutletLine = line;
            press.InletLines.Add(line);
        }

        var equalization = main.FirstOrDefault(m => m.Type == UnitOperationType.Equalization) ?? main[0];

        if (thickener is not null)
        {
            Link(thickener.Node, equalization.Entry, PidMedium.Water, null, "Supernatant recycle");
        }

        if (press is not null)
        {
            Link(press.Node, equalization.Entry, PidMedium.Water, null, "Filtrate recycle");
        }

        foreach (var u in units)
        {
            foreach (var spec in u.Template.Valves)
            {
                PidLine? line;
                if (spec.OnInlet)
                {
                    line = spec.Type == PidValveType.Check && u.PumpLine is not null
                        ? u.PumpLine
                        : u.InletLines.FirstOrDefault();
                }
                else
                {
                    line = u.OutletLine;
                }

                if (line is null) continue;

                diagram.Valves.Add(new PidValve
                {
                    TagNo = Take("V"),
                    PidLine = line,
                    ValveType = (int)spec.Type,
                    NominalSizeMm = spec.SizeMm ?? line.NominalSizeMm,
                    PositionOnLine = 0.5m,
                    IsNormallyOpen = spec.NormallyOpen
                });
            }

            foreach (var spec in u.Template.Instruments)
            {
                var tag = _tags.NextInstrument(spec.Type, tags);
                tags.Add(tag);

                diagram.Instruments.Add(new PidInstrument
                {
                    TagNo = tag,
                    PidNode = u.Node,
                    InstrumentType = (int)spec.Type,
                    Service = spec.Service,
                    RangeMin = spec.RangeMin,
                    RangeMax = spec.RangeMax,
                    Unit = spec.Unit
                });
            }
        }

        foreach (var group in diagram.Valves.GroupBy(v => v.PidLine))
        {
            var count = group.Count();
            var k = 0;
            foreach (var valve in group)
            {
                k++;
                valve.PositionOnLine = Math.Round((decimal)k / (count + 1), 4);
            }
        }

        return diagram;
    }

    private static UnitBuild NewUnit(List<EquipmentDto> items)
    {
        var first = items[0];
        var type = (UnitOperationType)first.UnitType;

        return new UnitBuild(
            first,
            type,
            EpcPidTemplateBuilder.Get(type),
            SplitPascal(type.ToString()),
            FlowOf(items));
    }

    private static PidMedium OutletMedium(UnitBuild from, UnitBuild next)
    {
        var nextIsZld = next.Type is UnitOperationType.Softener
            or UnitOperationType.MultiEffectEvaporator
            or UnitOperationType.AtfdCrystallizer;

        if (from.Type == UnitOperationType.ReverseOsmosis && nextIsZld) return PidMedium.Brine;
        if (from.Type == UnitOperationType.MultiEffectEvaporator) return PidMedium.Brine;

        return from.Template.OutMedium;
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

    private static decimal SelectDn(double? flowM3PerDay, PidMedium medium)
    {
        if (medium == PidMedium.Chemical) return 25m;
        if (medium == PidMedium.Air) return 150m;
        if (flowM3PerDay is null or <= 0) return EpcPidTemplateBuilder.DefaultLineSizeMm;

        var velocity = medium == PidMedium.Sludge ? 1.0 : 1.5;
        var q = flowM3PerDay.Value / 86400.0;
        var diameterMm = Math.Sqrt(4.0 * q / (Math.PI * velocity)) * 1000.0;

        var minimum = medium == PidMedium.Sludge ? 50m : 25m;

        foreach (var dn in StandardDn)
        {
            if (dn >= minimum && (double)dn >= diameterMm) return dn;
        }

        return StandardDn[^1];
    }

    private static string MaterialOf(PidMedium medium) => medium switch
    {
        PidMedium.Chemical => "HDPE",
        PidMedium.Brine => "SS316L",
        _ => "CS"
    };

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z])(?=[A-Z])", " ");

    private static PidDiagramSummaryDto ToSummary(PidDiagram d) => new()
    {
        Id = d.Id,
        ProjectId = d.ProjectId,
        DrawingNo = d.DrawingNo,
        Title = d.Title,
        RevisionNo = d.RevisionNo,
        Status = d.Status,
        StatusName = d.Status switch
        {
            1 => "Draft",
            2 => "In Review",
            3 => "Approved",
            4 => "Rejected",
            5 => "Superseded",
            _ => "Unknown"
        },
        NodeCount = d.Nodes.Count,
        LineCount = d.Lines.Count,
        ValveCount = d.Valves.Count,
        InstrumentCount = d.Instruments.Count,
        ApprovedBy = d.ApprovedBy,
        ApprovedAt = d.ApprovedAt,
        CreatedBy = d.CreatedBy,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt
    };

    private static Guid ProjectFolderId(long projectId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(projectId).CopyTo(bytes, 0);
        "EPCDRAW"u8.CopyTo(bytes.AsSpan(8));
        return new Guid(bytes);
    }

    private static string SafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "EPC" : cleaned;
    }
}