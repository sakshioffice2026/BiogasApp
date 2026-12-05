using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Model.ViewModel;
using BiogasApp.Epc.Repositories.Contracts;
using BiogasApp.Layout.Models;
using BiogasApp.Layout.Output;
using BiogasApp.Layout.Placement;
using BiogasApp.Layout.Sizing;
using BiogasApp.Model.DTOs;
using System.Text.Json;
using EquipmentShape = BiogasApp.Database.Enums.EquipmentShape;
using IArtifactStorage = BiogasApp.Repositories.Contracts.IArtifactStorage;

namespace BiogasApp.Epc.Business.Layout;

public class LayoutService : ILayoutService
{
    private const byte OriginAuto = 1;
    private const byte OriginManual = 2;
    private const byte StatusDraft = 1;

    private readonly ISiteLayoutRepository _layouts;
    private readonly IDrawingRepository _drawings;
    private readonly ISiteAssessmentService _sites;
    private readonly IProposalService _proposals;
    private readonly IProjectService _projects;
    private readonly IArtifactStorage _storage;

    public LayoutService(
        ISiteLayoutRepository layouts,
        IDrawingRepository drawings,
        ISiteAssessmentService sites,
        IProposalService proposals,
        IProjectService projects,
        IArtifactStorage storage)
    {
        _layouts = layouts;
        _drawings = drawings;
        _sites = sites;
        _proposals = proposals;
        _projects = projects;
        _storage = storage;
    }

    public async Task<IReadOnlyList<SiteLayoutSummaryDto>> GetVersionsAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var layouts = await _layouts.GetByProjectAsync(projectId, cancellationToken);
        return layouts.Select(x => Fill(new SiteLayoutSummaryDto(), x)).ToList();
    }

    public async Task<SiteLayoutDto?> GetLatestAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var layout = await _layouts.GetLatestAsync(projectId, cancellationToken);
        return layout is null ? null : await ToDtoAsync(layout, cancellationToken);
    }

    public async Task<SiteLayoutDto?> GetAsync(
        long layoutId,
        CancellationToken cancellationToken = default)
    {
        var layout = await _layouts.GetWithItemsAsync(layoutId, cancellationToken);
        return layout is null ? null : await ToDtoAsync(layout, cancellationToken);
    }

    public async Task<SiteLayoutDto> GenerateAsync(
        long projectId,
        string? createdBy = null,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadContextAsync(projectId, cancellationToken);

        var previous = await _layouts.GetLatestAsync(projectId, cancellationToken);
        if (previous is not null)
        {
            context.Input.LockedItems = ToPlaced(context, previous.Items)
                .Where(i => i.IsLocked)
                .Select(i => new LockedPlacement(i.EquipmentId, i.InstanceNo, i.X, i.Y, i.RotationDeg))
                .ToList();
        }

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Generate(context.Input);

        var layout = await SaveAsync(projectId, OriginAuto, context, result, rules, createdBy, cancellationToken);

        return await ToDtoAsync(layout, cancellationToken);
    }

    public async Task<SiteLayoutDto> SaveItemsAsync(
        long layoutId,
        IReadOnlyList<SiteLayoutItemDto> items,
        string? savedBy = null,
        CancellationToken cancellationToken = default)
    {
        var source = await _layouts.GetWithItemsAsync(layoutId, cancellationToken)
            ?? throw new InvalidOperationException("The layout version was not found.");

        var context = await LoadContextAsync(source.ProjectId, cancellationToken);
        var placed = ToPlaced(context, source.Items);

        foreach (var item in placed)
        {
            var equipmentId = context.EquipmentIds[item.EquipmentId];
            var edit = items.FirstOrDefault(
                x => x.EquipmentItemId == equipmentId && x.InstanceNo == item.InstanceNo);
            if (edit is null) continue;

            item.X = (double)edit.X;
            item.Y = (double)edit.Y;
            item.RotationDeg = (double)edit.RotationDeg;
            item.IsLocked = edit.IsLocked;
        }

        if (placed.Count == 0)
        {
            throw new InvalidOperationException("The layout no longer matches the project equipment. Generate a new layout.");
        }

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);

        var layout = await SaveAsync(source.ProjectId, OriginManual, context, result, rules, savedBy, cancellationToken);

        return await ToDtoAsync(layout, cancellationToken);
    }

    public async Task<DrawingFileDto> ExportDxfAsync(
        long layoutId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default)
    {
        var layout = await _layouts.GetWithItemsAsync(layoutId, cancellationToken)
            ?? throw new InvalidOperationException("The layout version was not found.");

        var project = await _projects.GetByIdAsync(layout.ProjectId, cancellationToken)
            ?? throw new InvalidOperationException($"Project {layout.ProjectId} was not found.");

        var context = await LoadContextAsync(layout.ProjectId, cancellationToken);
        var placed = ToPlaced(context, layout.Items);

        if (placed.Count == 0)
        {
            throw new InvalidOperationException("The layout no longer matches the project equipment. Generate a new layout.");
        }

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);
        var roads = RoadPlanner.Plan(context.Input, ZoneAssigner.Assign(context.Input), rules).Roads;

        var revision = await _drawings.GetNextRevisionNoAsync(layout.ProjectId, DrawingType.SiteLayout, cancellationToken);
        var drawingNo = $"{project.ProjectCode}-SL-01";

        var info = new TitleBlockInfo(
            ProjectName: project.Name,
            Location: string.IsNullOrWhiteSpace(project.SiteLocation)
                ? $"{context.Site.Latitude:0.0000}, {context.Site.Longitude:0.0000}"
                : project.SiteLocation,
            CapacityText: $"{context.Input.Equipment.Count} equipment items",
            DrawingNo: drawingNo,
            Revision: $"R{revision}",
            Date: DateTime.UtcNow,
            RuleSetName: "EPC assumed clearances",
            RuleSetVersion: rules.RuleSetVersion,
            LayoutOriginText: layout.Origin == OriginManual
                ? "Manually edited layout"
                : "Auto-generated layout",
            WarningSummary: result.Warnings.Count == 0
                ? "No warnings"
                : $"{result.Warnings.Count} warning(s). Review before issue.");

        var bytes = SiteDxfWriter.Write(context.Input, result, roads, info);
        var fileName = $"{SafeName(project.ProjectCode)}-SL-V{layout.VersionNo}-R{revision}.dxf";

        string filePath;
        using (var stream = new MemoryStream(bytes))
        {
            filePath = await _storage.SaveAsync(ProjectFolderId(layout.ProjectId), fileName, stream, cancellationToken);
        }

        var record = new DrawingRecord
        {
            ProjectId = layout.ProjectId,
            DrawingType = DrawingType.SiteLayout,
            DrawingNo = drawingNo,
            Title = "SITE LAYOUT",
            RevisionNo = revision,
            Status = StatusDraft,
            FileName = fileName,
            FilePath = filePath,
            GeneratedBy = generatedBy
        };

        await _drawings.AddAsync(record, cancellationToken);
        await _drawings.SaveChangesAsync(cancellationToken);
        await _drawings.SupersedePreviousAsync(layout.ProjectId, DrawingType.SiteLayout, record.Id, cancellationToken);

        return new DrawingFileDto
        {
            FileName = fileName,
            ContentType = "application/dxf",
            Content = bytes
        };
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    public async Task<EpcLayoutEditorViewModel?> GetEditorAsync(
        long projectId,
        long? layoutId = null,
        CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return null;

        var rules = new EpcClearanceRuleProvider();
        var model = new EpcLayoutEditorViewModel
        {
            ProjectId = projectId,
            ProjectKey = EpcIdCodec.Encode(projectId),
            ProjectName = project.Name,
            RuleSetName = "EPC assumed clearances",
            RuleSetVersion = rules.RuleSetVersion
        };

        var versions = await _layouts.GetByProjectAsync(projectId, cancellationToken);
        model.Versions = versions.Select(v => new EpcLayoutVersionItem
        {
            Key = EpcIdCodec.Encode(v.Id),
            Id = v.Id,
            VersionNo = v.VersionNo,
            Origin = v.Origin == OriginManual ? "Manual" : "Auto",
            RuleSetVersion = v.RuleSetVersion
        }).ToList();

        var site = await _sites.GetByProjectAsync(projectId, cancellationToken);
        if (site is not null)
        {
            model.IsPlotReady = site.PlotCorners.Count >= 3;
            model.SiteJson = JsonSerializer.Serialize(EpcLayoutEditorMapper.ToSiteDto(site), WebJson);
        }

        LayoutContext? context = null;
        try
        {
            context = await LoadContextAsync(projectId, cancellationToken);
        }
        catch (InvalidOperationException)
        {
        }

        if (context is not null)
        {
            model.EquipmentJson = JsonSerializer.Serialize(
                EpcLayoutEditorMapper.ToEquipmentDtos(projectId, context.Input), WebJson);

            var selected = layoutId.HasValue
                ? await _layouts.GetWithItemsAsync(layoutId.Value, cancellationToken)
                : await _layouts.GetLatestAsync(projectId, cancellationToken);

            if (selected is not null && selected.ProjectId == projectId)
            {
                var dto = BuildVersionDto(context, selected);
                model.ActiveLayoutKey = dto.Id;
                model.LayoutJson = JsonSerializer.Serialize(dto, WebJson);
            }
        }

        model.RunJson = JsonSerializer.Serialize(
            new { runId = model.ProjectKey, plotReady = model.IsPlotReady }, WebJson);

        return model;
    }

    public async Task<LayoutDto> GenerateDraftAsync(
        long projectId,
        IReadOnlyList<LayoutItemDto> lockedItems,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadContextAsync(projectId, cancellationToken);

        context.Input.LockedItems = lockedItems
            .Where(i => i.IsLocked && context.EquipmentIds.ContainsKey(i.EquipmentItemId))
            .Select(i => new LockedPlacement(i.EquipmentItemId, i.InstanceNo, i.X, i.Y, i.RotationDeg))
            .ToList();

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Generate(context.Input);

        return BuildDraftDto(projectId, context, result, rules, "Auto");
    }

    public async Task<LayoutDto> EvaluateAsync(
        long projectId,
        LayoutDto layout,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadContextAsync(projectId, cancellationToken);
        var placed = PlacedFromDto(context, layout);

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);

        return BuildDraftDto(projectId, context, result, rules, "Manual");
    }

    public async Task<LayoutDto> SaveVersionAsync(
        long projectId,
        LayoutDto layout,
        string? savedBy = null,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadContextAsync(projectId, cancellationToken);
        var placed = PlacedFromDto(context, layout);

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);

        var origin = string.Equals(layout.Origin, "Auto", StringComparison.OrdinalIgnoreCase)
            ? OriginAuto
            : OriginManual;

        var saved = await SaveAsync(projectId, origin, context, result, rules, savedBy, cancellationToken);

        return BuildVersionDto(context, saved);
    }

    public async Task<LayoutDto?> GetVersionAsync(
        long layoutId,
        CancellationToken cancellationToken = default)
    {
        var layout = await _layouts.GetWithItemsAsync(layoutId, cancellationToken);
        if (layout is null) return null;

        var context = await LoadContextAsync(layout.ProjectId, cancellationToken);

        return BuildVersionDto(context, layout);
    }

    public async Task<bool> DeleteVersionAsync(
        long layoutId,
        CancellationToken cancellationToken = default)
    {
        var layout = await _layouts.GetForUpdateAsync(layoutId, cancellationToken);
        if (layout is null) return false;

        _layouts.Remove(layout);
        await _layouts.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static List<PlacedItem> PlacedFromDto(LayoutContext context, LayoutDto layout)
    {
        var items = layout.Items.Where(i => context.EquipmentIds.ContainsKey(i.EquipmentItemId)).ToList();
        var placed = EpcLayoutEditorMapper.ToPlaced(items, context.Input);

        if (placed.Count == 0)
        {
            throw new InvalidOperationException("The layout no longer matches the project equipment. Generate a new layout.");
        }

        return placed;
    }

    private static LayoutDto BuildDraftDto(
        long projectId,
        LayoutContext context,
        LayoutResult result,
        EpcClearanceRuleProvider rules,
        string origin)
    {
        var roads = RoadPlanner.Plan(context.Input, ZoneAssigner.Assign(context.Input), rules).Roads;

        return EpcLayoutEditorMapper.ToLayoutDto(
            projectId, 0, 0, origin, rules.RuleSetVersion, null, DateTime.UtcNow,
            context.Input, result, roads);
    }

    private static LayoutDto BuildVersionDto(LayoutContext context, SiteLayout layout)
    {
        var rules = new EpcClearanceRuleProvider();
        var placed = ToPlaced(context, layout.Items);
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);
        var roads = RoadPlanner.Plan(context.Input, ZoneAssigner.Assign(context.Input), rules).Roads;

        return EpcLayoutEditorMapper.ToLayoutDto(
            layout.ProjectId,
            layout.Id,
            layout.VersionNo,
            layout.Origin == OriginManual ? "Manual" : "Auto",
            layout.RuleSetVersion,
            layout.CreatedBy,
            layout.CreatedAt,
            context.Input,
            result,
            roads);
    }
    private sealed record LayoutContext(
        SiteAssessmentDto Site,
        LayoutInput Input,
        IReadOnlyDictionary<Guid, long> EquipmentIds);

    private async Task<LayoutContext> LoadContextAsync(long projectId, CancellationToken cancellationToken)
    {
        var site = await _sites.GetByProjectAsync(projectId, cancellationToken)
            ?? throw new InvalidOperationException("Add the site details before generating a layout.");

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

        var built = EpcLayoutInputBuilder.Build(site, proposal);

        return new LayoutContext(site, built.Input, built.EquipmentIds);
    }

    // Matches stored items to current equipment by id, then by tag after a recalculation
    private static List<PlacedItem> ToPlaced(LayoutContext context, IEnumerable<SiteLayoutItem> stored)
    {
        var current = FootprintBuilder.Expand(context.Input.Equipment);
        var saved = stored.ToList();
        var placed = new List<PlacedItem>();

        foreach (var item in current)
        {
            var equipmentId = context.EquipmentIds[item.EquipmentId];
            var match = saved.FirstOrDefault(
                    x => x.EquipmentItemId == equipmentId && x.InstanceNo == item.InstanceNo)
                ?? saved.FirstOrDefault(
                    x => string.Equals(x.TagNo, item.Tag, StringComparison.OrdinalIgnoreCase)
                         && x.InstanceNo == item.InstanceNo);
            if (match is null) continue;

            item.X = (double)match.X;
            item.Y = (double)match.Y;
            item.RotationDeg = (double)match.RotationDeg;
            item.IsLocked = match.IsLocked;
            placed.Add(item);
        }

        return placed;
    }

    private async Task<SiteLayout> SaveAsync(
        long projectId,
        byte origin,
        LayoutContext context,
        LayoutResult result,
        EpcClearanceRuleProvider rules,
        string? createdBy,
        CancellationToken cancellationToken)
    {
        var roads = RoadPlanner.Plan(context.Input, ZoneAssigner.Assign(context.Input), rules).Roads;

        var roadPoints = roads
            .Select(r => r.Points.Select(p => new SitePointDto { X = p.X, Y = p.Y }).ToList())
            .ToList();

        var warnings = result.Warnings.Select(w => new SiteLayoutWarningDto
        {
            Code = w.Code,
            Message = w.Message,
            EquipmentItemId = w.EquipmentId.HasValue
                              && context.EquipmentIds.TryGetValue(w.EquipmentId.Value, out var id)
                ? id
                : null,
            InstanceNo = w.InstanceNo ?? 1,
            ActualDistanceM = w.ActualDistanceM,
            RequiredDistanceM = w.RequiredDistanceM
        }).ToList();

        var layout = new SiteLayout
        {
            ProjectId = projectId,
            VersionNo = await _layouts.GetNextVersionNoAsync(projectId, cancellationToken),
            Origin = origin,
            RuleSetVersion = rules.RuleSetVersion,
            RoadsJson = JsonSerializer.Serialize(roadPoints),
            WarningsJson = JsonSerializer.Serialize(warnings),
            CreatedBy = createdBy,
            Items = result.Items.Select(i => new SiteLayoutItem
            {
                EquipmentItemId = context.EquipmentIds[i.EquipmentId],
                TagNo = i.Tag,
                InstanceNo = i.InstanceNo,
                X = Math.Round((decimal)i.X, 3),
                Y = Math.Round((decimal)i.Y, 3),
                RotationDeg = Math.Round((decimal)i.RotationDeg, 2),
                IsLocked = i.IsLocked
            }).ToList()
        };

        await _layouts.AddAsync(layout, cancellationToken);
        await _layouts.SaveChangesAsync(cancellationToken);

        return layout;
    }

    private async Task<SiteLayoutDto> ToDtoAsync(SiteLayout layout, CancellationToken cancellationToken)
    {
        var dto = Fill(new SiteLayoutDto(), layout);
        dto.RuleSetVersion = layout.RuleSetVersion;
        dto.Roads = Read<List<List<SitePointDto>>>(layout.RoadsJson);
        dto.Warnings = Read<List<SiteLayoutWarningDto>>(layout.WarningsJson);

        LayoutContext context;
        try
        {
            context = await LoadContextAsync(layout.ProjectId, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            return dto;
        }

        var placed = ToPlaced(context, layout.Items);

        dto.Items = placed.Select(i => new SiteLayoutItemDto
        {
            EquipmentItemId = context.EquipmentIds[i.EquipmentId],
            TagNo = i.Tag,
            Name = i.Name,
            InstanceNo = i.InstanceNo,
            X = Math.Round((decimal)i.X, 3),
            Y = Math.Round((decimal)i.Y, 3),
            RotationDeg = Math.Round((decimal)i.RotationDeg, 2),
            WidthM = Math.Round((decimal)i.WidthM, 2),
            LengthM = Math.Round((decimal)i.LengthM, 2),
            IsCircle = i.Shape == EquipmentShape.Circle,
            IsLocked = i.IsLocked
        }).ToList();

        var rules = new EpcClearanceRuleProvider();
        var result = new PlacementEngine(rules).Evaluate(context.Input, placed);
        var roads = RoadPlanner.Plan(context.Input, ZoneAssigner.Assign(context.Input), rules).Roads;

        dto.PreviewSvg = SvgPreviewBuilder.Build(context.Input, result, roads);

        return dto;
    }

    private static T Fill<T>(T dto, SiteLayout layout) where T : SiteLayoutSummaryDto
    {
        dto.Id = layout.Id;
        dto.ProjectId = layout.ProjectId;
        dto.VersionNo = layout.VersionNo;
        dto.Origin = layout.Origin;
        dto.OriginName = layout.Origin == OriginManual ? "Manual" : "Auto";
        dto.CreatedBy = layout.CreatedBy;
        dto.CreatedAt = layout.CreatedAt;
        return dto;
    }

    private static T Read<T>(string? json) where T : new()
    {
        if (string.IsNullOrWhiteSpace(json)) return new T();

        try
        {
            return JsonSerializer.Deserialize<T>(json) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }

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
