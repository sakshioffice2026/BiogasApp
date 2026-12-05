using BiogasApp.Business.Hazop;
using BiogasApp.Database;
using BiogasApp.Database.Enums;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Business.Pid;
using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Repositories.Contracts;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;
using Microsoft.EntityFrameworkCore;
using EpcEntities = BiogasApp.Epc.Database.Entities;

namespace BiogasApp.Epc.Business.Hazop;

public sealed class EpcHazopService : IEpcHazopService
{
    private const byte Draft = 0;
    private const byte InReview = 1;
    private const byte Approved = 2;

    private readonly AppDbContext _epcDb;
    private readonly ApplicationDbContext _sharedDb;
    private readonly IEpcHazopRepository _hazop;
    private readonly IPidRepository _pid;
    private readonly HazopNodeBuilder _nodeBuilder;
    private readonly HazopDeviationGenerator _generator;

    public EpcHazopService(
        AppDbContext epcDb,
        ApplicationDbContext sharedDb,
        IEpcHazopRepository hazop,
        IPidRepository pid,
        HazopNodeBuilder nodeBuilder,
        HazopDeviationGenerator generator)
    {
        _epcDb = epcDb;
        _sharedDb = sharedDb;
        _hazop = hazop;
        _pid = pid;
        _nodeBuilder = nodeBuilder;
        _generator = generator;
    }

    public async Task<HazopIndexViewModel?> GetIndexAsync(
        Guid pidDiagramId,
        CancellationToken cancellationToken = default)
    {
        var diagramId = EpcIdCodec.Decode(pidDiagramId);
        if (diagramId <= 0) return null;

        var diagram = await _pid.GetWithDetailsAsync(
            diagramId, cancellationToken);

        if (diagram == null) return null;

        var projectName = await _epcDb.Projects
            .AsNoTracking()
            .Where(x => x.Id == diagram.ProjectId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var studies = await _hazop.GetStudiesByDiagramAsync(
            diagramId, cancellationToken);

        return new HazopIndexViewModel
        {
            PidDiagramId = EpcIdCodec.Encode(diagram.Id),
            ProjectId = EpcIdCodec.Encode(diagram.ProjectId),
            SimulationRunId = Guid.Empty,
            ProjectName = projectName,
            DrawingNo = diagram.DrawingNo,
            DiagramTitle = diagram.Title,
            PidRevisionNo = diagram.RevisionNo,
            IsPidReadOnly = diagram.Status == Approved,
            Studies = studies.Select(s =>
            {
                var deviations = s.Nodes
                    .SelectMany(n => n.Deviations)
                    .ToList();

                return new HazopStudyListItemDto
                {
                    Id = EpcIdCodec.Encode(s.Id),
                    StudyRevisionNo = s.StudyRevisionNo,
                    PidRevisionNo = s.PidRevisionNo,
                    Title = s.Title,
                    Status = (HazopStatus)s.Status,
                    NodeCount = s.Nodes.Count,
                    DeviationCount = deviations.Count,
                    HighRiskCount = deviations.Count(
                        d => d.RiskLevel == RiskLevel.High),
                    MissingSafeguardCount = deviations.Count(
                        d => d.HasMissingSafeguard),
                    CreatedBy = s.CreatedBy,
                    CreatedAt = s.CreatedAt
                };
            }).ToList()
        };
    }

    public async Task<EpcHazopGenerateResult> GenerateAsync(
        Guid pidDiagramId,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var diagramId = EpcIdCodec.Decode(pidDiagramId);
        if (diagramId <= 0)
            return EpcHazopGenerateResult.Fail("Invalid EPC P&ID ID.");

        var epcDiagram = await _pid.GetWithDetailsAsync(
            diagramId, cancellationToken);

        if (epcDiagram == null)
            return EpcHazopGenerateResult.Fail("P&ID diagram not found.");

        var rules = await _sharedDb.HazopRuleTemplates
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(cancellationToken);

        if (rules.Count == 0)
            return EpcHazopGenerateResult.Fail(
                "No active HAZOP rules found.");

        var (sharedDiagram, idMap) =
            EpcPidMapper.ToBiogas(epcDiagram);

        var sharedNodes = _nodeBuilder.Build(sharedDiagram);

        if (sharedNodes.Count == 0)
            return EpcHazopGenerateResult.Fail(
                "This P&ID has no equipment nodes to study.");

        _generator.Generate(
            sharedDiagram,
            sharedNodes,
            rules,
            user);

        var epcNodes = new List<EpcEntities.HazopNode>();

        foreach (var sharedNode in sharedNodes)
        {
            var epcPidNodeId = sharedNode.PidEquipmentNodeId.HasValue
                ? EpcPidIdMap.Decode(
                    sharedNode.PidEquipmentNodeId.Value,
                    EpcPidIdMap.NodeKind)
                : 0;

            var epcNode = new EpcEntities.HazopNode
            {
                TenantId = epcDiagram.TenantId,
                PidNodeId = epcPidNodeId > 0
                    ? epcPidNodeId
                    : null,
                NodeNo = sharedNode.NodeNo,
                Tag = sharedNode.Tag,
                Name = sharedNode.Name,
                EquipmentType = sharedNode.EquipmentType,
                DesignIntent = sharedNode.DesignIntent,
                DesignConditions = sharedNode.DesignConditions,
                LineNos = sharedNode.LineNos,
                IsChangedInRevision = false,
                SortOrder = sharedNode.SortOrder
            };

            foreach (var sharedDeviation in sharedNode.Deviations)
            {
                epcNode.Deviations.Add(new EpcEntities.HazopDeviation
                {
                    TenantId = epcDiagram.TenantId,
                    RuleTemplateId = sharedDeviation.RuleTemplateId,
                    GuideWord = sharedDeviation.GuideWord,
                    Parameter = sharedDeviation.Parameter,
                    Deviation = sharedDeviation.Deviation,
                    Causes = sharedDeviation.Causes,
                    Consequences = sharedDeviation.Consequences,
                    Safeguards = sharedDeviation.Safeguards,
                    HasMissingSafeguard =
                        sharedDeviation.HasMissingSafeguard,
                    MissingSafeguardNote =
                        sharedDeviation.MissingSafeguardNote,
                    Severity = sharedDeviation.Severity,
                    Likelihood = sharedDeviation.Likelihood,
                    RiskScore = sharedDeviation.RiskScore,
                    RiskLevel = sharedDeviation.RiskLevel,
                    RecommendedAction =
                        sharedDeviation.RecommendedAction,
                    IsGenerated = true,
                    IsReviewed = false,
                    IsChangedInRevision = false,
                    SortOrder = sharedDeviation.SortOrder,
                    CreatedBy = user
                });
            }

            epcNodes.Add(epcNode);
        }

        var study = new EpcEntities.HazopStudy
        {
            TenantId = epcDiagram.TenantId,
            PidDiagramId = epcDiagram.Id,
            Title = $"HAZOP - {epcDiagram.DrawingNo} Rev {epcDiagram.RevisionNo}",
            Status = Draft,
            CreatedBy = user
        };

        var studyId = await _hazop.CreateStudyAsync(
            study, cancellationToken);

        var saved = await _hazop.ReplaceStudyContentAsync(
            studyId,
            epcNodes,
            user,
            cancellationToken);

        if (!saved)
            return EpcHazopGenerateResult.Fail(
                "HAZOP study content could not be saved.");

        return EpcHazopGenerateResult.Ok(
            EpcIdCodec.Encode(studyId));
    }

    public async Task<HazopStudyDto?> GetStudyAsync(
        Guid studyId,
        CancellationToken cancellationToken = default)
    {
        var id = EpcIdCodec.Decode(studyId);
        if (id <= 0) return null;

        var study = await _hazop.GetStudyAsync(
            id, cancellationToken);

        if (study == null) return null;

        return await MapStudyAsync(study, cancellationToken);
    }

    public async Task<HazopStudyViewModel?> GetStudyViewAsync(
        Guid studyId,
        Guid? nodeId,
        CancellationToken cancellationToken = default)
    {
        var study = await GetStudyAsync(
            studyId, cancellationToken);

        if (study == null) return null;

        var selectedNode = nodeId.HasValue
            && study.Nodes.Any(x => x.Id == nodeId.Value)
                ? nodeId
                : study.Nodes
                    .OrderBy(x => x.NodeNo)
                    .Select(x => (Guid?)x.Id)
                    .FirstOrDefault();

        var diagram = await _pid.GetWithDetailsAsync(
            EpcIdCodec.Decode(study.PidDiagramId),
            cancellationToken);

        return new HazopStudyViewModel
        {
            Study = study,
            SelectedNodeId = selectedNode,
            IsReadOnly = study.Status == HazopStatus.Approved,
            PidRevisionChanged = diagram != null
                && diagram.RevisionNo != study.PidRevisionNo
        };
    }

    public async Task<HazopDeviationDto?> SaveRowAsync(
        HazopRowSaveRequest request,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var deviationId = EpcIdCodec.Decode(request.DeviationId);
        if (deviationId <= 0) return null;

        var deviation = await _hazop.GetDeviationForUpdateAsync(
            deviationId, cancellationToken);

        if (deviation?.HazopNode?.HazopStudy == null)
            return null;

        if (deviation.HazopNode.HazopStudy.Status == Approved)
            throw new InvalidOperationException(
                "Approved HAZOP studies cannot be edited.");

        var now = DateTime.UtcNow;

        deviation.Causes = Clean(request.Causes);
        deviation.Consequences = Clean(request.Consequences);
        deviation.Safeguards = Clean(request.Safeguards);
        deviation.Severity = RiskMatrix.Clamp(request.Severity);
        deviation.Likelihood = RiskMatrix.Clamp(request.Likelihood);
        deviation.RiskScore = RiskMatrix.Score(
            deviation.Severity, deviation.Likelihood);
        deviation.RiskLevel = RiskMatrix.LevelOf(
            deviation.RiskScore);
        deviation.RecommendedAction = Clean(
            request.RecommendedAction);
        deviation.IsReviewed = request.IsReviewed;
        deviation.UpdatedBy = user;
        deviation.UpdatedAt = now;

        var action = deviation.Actions
            .OrderBy(x => x.ActionNo)
            .FirstOrDefault();

        var hasActionInput =
            !string.IsNullOrWhiteSpace(request.ActionOwner)
            || request.ActionDueDate.HasValue
            || request.ActionStatus.HasValue;

        if (action == null
            && hasActionInput
            && !string.IsNullOrWhiteSpace(deviation.RecommendedAction))
        {
            action = new EpcEntities.HazopAction
            {
                TenantId = deviation.TenantId,
                HazopDeviationId = deviation.Id,
                ActionNo = 1,
                Description = deviation.RecommendedAction,
                CreatedBy = user
            };

            deviation.Actions.Add(action);
        }

        if (action != null)
        {
            action.Description =
                deviation.RecommendedAction ?? action.Description;
            action.Owner = Clean(request.ActionOwner);
            action.DueDate = request.ActionDueDate;
            action.UpdatedBy = user;

            if (request.ActionStatus.HasValue)
            {
                var wasClosed =
                    action.Status == HazopActionStatus.Closed;

                action.Status = request.ActionStatus.Value;

                if (action.Status == HazopActionStatus.Closed
                    && !wasClosed)
                {
                    action.ClosedAt = now;
                    action.ClosedBy = user;
                }
                else if (action.Status != HazopActionStatus.Closed)
                {
                    action.ClosedAt = null;
                    action.ClosedBy = null;
                }
            }
        }

        await _hazop.SaveChangesAsync(cancellationToken);

        return MapDeviation(deviation);
    }

    public async Task<HazopDeviationDto?> AddRowAsync(
        HazopAddRowRequest request,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var nodeId = EpcIdCodec.Decode(request.HazopNodeId);
        if (nodeId <= 0) return null;

        var node = await _hazop.GetNodeAsync(
            nodeId, cancellationToken);

        if (node == null) return null;

        if (node.HazopStudy?.Status == Approved)
            throw new InvalidOperationException(
                "Approved HAZOP studies cannot be edited.");

        var guide = request.GuideWord == GuideWord.OtherThan
            ? "Other than"
            : request.GuideWord.ToString();

        var text = string.IsNullOrWhiteSpace(request.Deviation)
            ? $"{guide} {request.Parameter.ToString().ToLowerInvariant()}"
            : request.Deviation.Trim();

        var deviation = new EpcEntities.HazopDeviation
        {
            TenantId = node.TenantId,
            HazopNodeId = node.Id,
            GuideWord = request.GuideWord,
            Parameter = request.Parameter,
            Deviation = text,
            Severity = 1,
            Likelihood = 1,
            RiskScore = 1,
            RiskLevel = RiskLevel.Low,
            IsGenerated = false,
            IsReviewed = false,
            SortOrder = await _hazop.GetNextDeviationSortOrderAsync(
                node.Id, cancellationToken),
            CreatedBy = user
        };

        var added = await _hazop.AddDeviationAsync(
            deviation, cancellationToken);

        return MapDeviation(added);
    }

    public async Task<bool> DeleteRowAsync(
        Guid deviationId,
        CancellationToken cancellationToken = default)
    {
        var id = EpcIdCodec.Decode(deviationId);
        if (id <= 0) return false;

        var deviation = await _hazop.GetDeviationForUpdateAsync(
            id, cancellationToken);

        if (deviation?.HazopNode?.HazopStudy == null)
            return false;

        if (deviation.HazopNode.HazopStudy.Status == Approved)
            throw new InvalidOperationException(
                "Approved HAZOP studies cannot be edited.");

        return await _hazop.DeleteDeviationAsync(
            id, cancellationToken);
    }

    public async Task<bool> SetStatusAsync(
        HazopSetStatusRequest request,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var id = EpcIdCodec.Decode(request.StudyId);
        if (id <= 0) return false;

        if (!Enum.IsDefined(request.Status))
            throw new InvalidOperationException("Invalid HAZOP status.");

        var study = await _hazop.GetStudyForUpdateAsync(
            id, cancellationToken);

        if (study == null) return false;

        study.Status = (byte)request.Status;
        study.Remarks = Clean(request.Remarks) ?? study.Remarks;
        study.UpdatedBy = user;

        if (request.Status == HazopStatus.Approved)
        {
            study.ApprovedBy = user;
            study.ApprovedAt = DateTime.UtcNow;
        }
        else
        {
            study.ApprovedBy = null;
            study.ApprovedAt = null;
        }

        await _hazop.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Guid?> CreateRevisionAsync(
        Guid studyId,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var id = EpcIdCodec.Decode(studyId);
        if (id <= 0) return null;

        var newId = await _hazop.CreateRevisionAsync(
            id, user, cancellationToken);

        return newId.HasValue
            ? EpcIdCodec.Encode(newId.Value)
            : null;
    }

    public async Task<bool> DeleteStudyAsync(
        Guid studyId,
        CancellationToken cancellationToken = default)
    {
        var id = EpcIdCodec.Decode(studyId);
        if (id <= 0) return false;

        var study = await _hazop.GetStudyAsync(
            id, cancellationToken);

        if (study == null) return false;

        if (study.Status == Approved)
            throw new InvalidOperationException(
                "Approved HAZOP studies cannot be deleted.");

        return await _hazop.DeleteStudyAsync(
            id, cancellationToken);
    }

    // EPC HAZOP export requires an EPC-specific export adapter.
    // The shared IHazopExport accepts global Biogas study IDs.
    public Task<byte[]?> ExportExcelAsync(
        Guid studyId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<byte[]?>(null);

    public Task<byte[]?> ExportPdfAsync(
        Guid studyId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<byte[]?>(null);

    private async Task<HazopStudyDto> MapStudyAsync(
        EpcEntities.HazopStudy study,
        CancellationToken cancellationToken)
    {
        var diagram = await _pid.GetWithDetailsAsync(
            study.PidDiagramId, cancellationToken);

        var projectName = diagram == null
            ? string.Empty
            : await _epcDb.Projects
                .AsNoTracking()
                .Where(x => x.Id == diagram.ProjectId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var nodes = study.Nodes
            .OrderBy(x => x.NodeNo)
            .Select(MapNode)
            .ToList();

        var deviations = nodes
            .SelectMany(x => x.Deviations)
            .ToList();

        return new HazopStudyDto
        {
            Id = EpcIdCodec.Encode(study.Id),
            PidDiagramId = EpcIdCodec.Encode(study.PidDiagramId),
            PidRevisionId = EpcIdCodec.EncodeOrNull(
                study.PidRevisionId),
            PidRevisionNo = study.PidRevisionNo,
            StudyRevisionNo = study.StudyRevisionNo,
            Title = study.Title,
            DrawingNo = diagram?.DrawingNo ?? string.Empty,
            ProjectName = projectName,
            Status = (HazopStatus)study.Status,
            Remarks = study.Remarks,
            CreatedBy = study.CreatedBy,
            CreatedAt = study.CreatedAt,
            ApprovedBy = study.ApprovedBy,
            ApprovedAt = study.ApprovedAt,
            Nodes = nodes,
            Summary = new HazopSummaryDto
            {
                NodeCount = nodes.Count,
                DeviationCount = deviations.Count,
                HighRiskCount = deviations.Count(
                    x => x.RiskLevel == RiskLevel.High),
                MissingSafeguardCount = deviations.Count(
                    x => x.HasMissingSafeguard),
                OpenActionCount = deviations
                    .SelectMany(x => x.Actions)
                    .Count(x => x.Status != HazopActionStatus.Closed)
            }
        };
    }

    private static HazopNodeDto MapNode(EpcEntities.HazopNode node)
    {
        return new HazopNodeDto
        {
            Id = EpcIdCodec.Encode(node.Id),
            PidEquipmentNodeId = node.PidNodeId.HasValue
                ? EpcPidIdMap.IdFor(
                    node.PidNodeId.Value,
                    EpcPidIdMap.NodeKind)
                : null,
            NodeNo = node.NodeNo,
            Tag = node.Tag,
            Name = node.Name,
            EquipmentType = node.EquipmentType,
            DesignIntent = node.DesignIntent,
            DesignConditions = node.DesignConditions,
            LineNos = node.LineNos,
            IsChangedInRevision = node.IsChangedInRevision,
            Deviations = node.Deviations
                .OrderBy(x => x.SortOrder)
                .Select(MapDeviation)
                .ToList()
        };
    }

    private static HazopDeviationDto MapDeviation(
        EpcEntities.HazopDeviation deviation)
    {
        return new HazopDeviationDto
        {
            Id = EpcIdCodec.Encode(deviation.Id),
            HazopNodeId = EpcIdCodec.Encode(deviation.HazopNodeId),
            GuideWord = deviation.GuideWord,
            Parameter = deviation.Parameter,
            Deviation = deviation.Deviation,
            Causes = deviation.Causes,
            Consequences = deviation.Consequences,
            Safeguards = deviation.Safeguards,
            HasMissingSafeguard = deviation.HasMissingSafeguard,
            MissingSafeguardNote = deviation.MissingSafeguardNote,
            Severity = deviation.Severity,
            Likelihood = deviation.Likelihood,
            RiskScore = deviation.RiskScore,
            RiskLevel = deviation.RiskLevel,
            RecommendedAction = deviation.RecommendedAction,
            IsGenerated = deviation.IsGenerated,
            IsReviewed = deviation.IsReviewed,
            IsChangedInRevision = deviation.IsChangedInRevision,
            UpdatedBy = deviation.UpdatedBy,
            UpdatedAt = deviation.UpdatedAt,
            Actions = deviation.Actions
                .OrderBy(x => x.ActionNo)
                .Select(x => new HazopActionDto
                {
                    Id = EpcIdCodec.Encode(x.Id),
                    HazopDeviationId =
                        EpcIdCodec.Encode(x.HazopDeviationId),
                    ActionNo = x.ActionNo,
                    Description = x.Description,
                    Owner = x.Owner,
                    DueDate = x.DueDate,
                    Status = x.Status,
                    ClosureRemarks = x.ClosureRemarks,
                    ClosedAt = x.ClosedAt,
                    ClosedBy = x.ClosedBy
                })
                .ToList()
        };
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}