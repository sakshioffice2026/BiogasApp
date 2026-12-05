using BiogasApp.Database;
using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;
using BiogasApp.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Repositories.Repositories;

public class HazopRepository : IHazopRepository
{
    private const int MediumFrom = 8;
    private const int HighFrom = 15;

    private readonly ApplicationDbContext _db;

    public HazopRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<HazopIndexViewModel?> GetIndexAsync(Guid pidDiagramId, CancellationToken cancellationToken = default)
    {
        var d = await _db.PidDiagrams.AsNoTracking()
            .Where(x => x.Id == pidDiagramId)
            .Select(x => new
            {
                x.Id,
                x.ProjectId,
                x.SimulationRunId,
                x.DrawingNo,
                x.Title,
                x.RevisionNo,
                x.Status,
                ProjectName = x.Project != null ? x.Project.Name : string.Empty
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (d == null) return null;

        var studies = await _db.HazopStudies.AsNoTracking()
            .Where(s => s.PidDiagramId == pidDiagramId)
            .OrderByDescending(s => s.StudyRevisionNo)
            .Select(s => new HazopStudyListItemDto
            {
                Id = s.Id,
                StudyRevisionNo = s.StudyRevisionNo,
                PidRevisionNo = s.PidRevisionNo,
                Title = s.Title,
                Status = s.Status,
                NodeCount = s.Nodes.Count,
                DeviationCount = s.Nodes.SelectMany(n => n.Deviations).Count(),
                HighRiskCount = s.Nodes.SelectMany(n => n.Deviations).Count(x => x.RiskLevel == RiskLevel.High),
                MissingSafeguardCount = s.Nodes.SelectMany(n => n.Deviations).Count(x => x.HasMissingSafeguard),
                CreatedBy = s.CreatedBy,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new HazopIndexViewModel
        {
            PidDiagramId = d.Id,
            ProjectId = d.ProjectId,
            SimulationRunId = d.SimulationRunId,
            ProjectName = d.ProjectName,
            DrawingNo = d.DrawingNo,
            DiagramTitle = d.Title,
            PidRevisionNo = d.RevisionNo,
            IsPidReadOnly = d.Status == PidApprovalStatus.Approved || d.Status == PidApprovalStatus.Superseded,
            Studies = studies
        };
    }

    public async Task<PidDiagram?> GetDiagramForGenerationAsync(Guid pidDiagramId, CancellationToken cancellationToken = default)
    {
        return await _db.PidDiagrams.AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.Nodes)
            .Include(d => d.Lines)
            .Include(d => d.Valves)
            .Include(d => d.Instruments)
            .FirstOrDefaultAsync(d => d.Id == pidDiagramId, cancellationToken);
    }

    public async Task<List<HazopRuleTemplate>> GetActiveRulesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.HazopRuleTemplates.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid> CreateStudyAsync(HazopStudy study, CancellationToken cancellationToken = default)
    {
        var diagram = await _db.PidDiagrams.AsNoTracking()
            .Where(d => d.Id == study.PidDiagramId)
            .Select(d => new { d.RevisionNo, d.DrawingNo })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("P&ID diagram not found.");

        var maxRevision = await _db.HazopStudies
            .Where(s => s.PidDiagramId == study.PidDiagramId)
            .Select(s => (int?)s.StudyRevisionNo)
            .MaxAsync(cancellationToken) ?? 0;

        if (study.Id == Guid.Empty) study.Id = Guid.NewGuid();

        study.StudyRevisionNo = maxRevision + 1;
        study.PidRevisionNo = diagram.RevisionNo;
        study.PidRevisionId = await _db.PidRevisions
            .Where(r => r.PidDiagramId == study.PidDiagramId && r.RevisionNo == diagram.RevisionNo)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(study.Title))
        {
            study.Title = $"HAZOP study {diagram.DrawingNo} Rev {study.StudyRevisionNo}";
        }

        foreach (var node in study.Nodes)
        {
            node.HazopStudyId = study.Id;
        }

        _db.HazopStudies.Add(study);
        await _db.SaveChangesAsync(cancellationToken);
        return study.Id;
    }

    public async Task<bool> ReplaceStudyContentAsync(Guid studyId, List<HazopNode> nodes, string? user, CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations).ThenInclude(d => d.Actions)
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

        if (study == null || study.Status == HazopStatus.Approved) return false;

        var oldNodes = study.Nodes.ToList();

        foreach (var node in nodes)
        {
            node.HazopStudyId = study.Id;
            var oldNode = oldNodes.FirstOrDefault(o => string.Equals(o.Tag, node.Tag, StringComparison.OrdinalIgnoreCase));
            var oldDeviations = oldNode?.Deviations.ToList() ?? new List<HazopDeviation>();

            foreach (var dev in node.Deviations)
            {
                var old = oldDeviations.FirstOrDefault(o => o.IsGenerated && o.GuideWord == dev.GuideWord && o.Parameter == dev.Parameter);
                if (old == null || !old.IsReviewed) continue;

                dev.IsChangedInRevision = !string.Equals(old.Safeguards, dev.Safeguards, StringComparison.Ordinal);
                dev.Causes = old.Causes;
                dev.Consequences = old.Consequences;
                dev.Severity = old.Severity;
                dev.Likelihood = old.Likelihood;
                dev.RiskScore = old.RiskScore;
                dev.RiskLevel = old.RiskLevel;
                dev.RecommendedAction = old.RecommendedAction;
                dev.IsReviewed = true;
                CloneActions(old, dev);
            }

            var nextOrder = node.Deviations.Count == 0 ? 0 : node.Deviations.Max(x => x.SortOrder);
            foreach (var manual in oldDeviations.Where(o => !o.IsGenerated).OrderBy(o => o.SortOrder))
            {
                node.Deviations.Add(CloneDeviation(manual, node.Id, ++nextOrder));
            }

            node.IsChangedInRevision = oldNode == null || node.Deviations.Any(d => d.IsChangedInRevision);
        }

        _db.HazopNodes.RemoveRange(oldNodes);

        foreach (var node in nodes)
        {
            _db.HazopNodes.Add(node);
        }

        var diagramRevision = await _db.PidDiagrams.AsNoTracking()
            .Where(d => d.Id == study.PidDiagramId)
            .Select(d => d.RevisionNo)
            .FirstOrDefaultAsync(cancellationToken);

        study.PidRevisionNo = diagramRevision;
        study.Status = HazopStatus.Draft;
        study.UpdatedBy = user;
        study.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<HazopStudyDto?> GetStudyAsync(Guid studyId, CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies.AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations).ThenInclude(d => d.Actions)
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

        if (study == null) return null;

        var info = await _db.PidDiagrams.AsNoTracking()
            .Where(d => d.Id == study.PidDiagramId)
            .Select(d => new
            {
                d.DrawingNo,
                ProjectName = d.Project != null ? d.Project.Name : string.Empty
            })
            .FirstOrDefaultAsync(cancellationToken);

        var dto = new HazopStudyDto
        {
            Id = study.Id,
            PidDiagramId = study.PidDiagramId,
            PidRevisionId = study.PidRevisionId,
            PidRevisionNo = study.PidRevisionNo,
            StudyRevisionNo = study.StudyRevisionNo,
            Title = study.Title,
            DrawingNo = info?.DrawingNo ?? string.Empty,
            ProjectName = info?.ProjectName ?? string.Empty,
            Status = study.Status,
            Remarks = study.Remarks,
            CreatedBy = study.CreatedBy,
            CreatedAt = study.CreatedAt,
            ApprovedBy = study.ApprovedBy,
            ApprovedAt = study.ApprovedAt,
            Nodes = study.Nodes
                .OrderBy(n => n.NodeNo)
                .Select(ToDto)
                .ToList()
        };

        var deviations = dto.Nodes.SelectMany(n => n.Deviations).ToList();
        dto.Summary = new HazopSummaryDto
        {
            NodeCount = dto.Nodes.Count,
            DeviationCount = deviations.Count,
            HighRiskCount = deviations.Count(d => d.RiskLevel == RiskLevel.High),
            MissingSafeguardCount = deviations.Count(d => d.HasMissingSafeguard),
            OpenActionCount = deviations.SelectMany(d => d.Actions).Count(a => a.Status != HazopActionStatus.Closed)
        };

        return dto;
    }

    public async Task<HazopDeviationDto?> SaveRowAsync(HazopRowSaveRequest request, string? user, CancellationToken cancellationToken = default)
    {
        var dev = await _db.HazopDeviations
            .Include(d => d.Actions)
            .FirstOrDefaultAsync(d => d.Id == request.DeviationId, cancellationToken);

        if (dev == null || await IsLockedAsync(dev.HazopNodeId, cancellationToken)) return null;

        var now = DateTime.UtcNow;

        dev.Causes = Clean(request.Causes);
        dev.Consequences = Clean(request.Consequences);
        dev.Safeguards = Clean(request.Safeguards);
        dev.Severity = ClampScale(request.Severity);
        dev.Likelihood = ClampScale(request.Likelihood);
        dev.RiskScore = dev.Severity * dev.Likelihood;
        dev.RiskLevel = LevelOf(dev.RiskScore);
        dev.RecommendedAction = Clean(request.RecommendedAction);
        dev.IsReviewed = request.IsReviewed;
        dev.UpdatedBy = user;
        dev.UpdatedAt = now;

        var hasActionInput = !string.IsNullOrWhiteSpace(request.ActionOwner)
            || request.ActionDueDate.HasValue
            || request.ActionStatus.HasValue;

        var action = dev.Actions.OrderBy(a => a.ActionNo).FirstOrDefault();

        if (action == null)
        {
            if (hasActionInput && !string.IsNullOrWhiteSpace(dev.RecommendedAction))
            {
                action = new HazopAction
                {
                    Id = Guid.NewGuid(),
                    TenantId = dev.TenantId,
                    HazopDeviationId = dev.Id,
                    ActionNo = 1,
                    Description = dev.RecommendedAction!,
                    CreatedBy = user,
                    CreatedAt = now
                };
                ApplyActionInput(action, request, user, now);
                _db.HazopActions.Add(action);
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(dev.RecommendedAction))
            {
                action.Description = dev.RecommendedAction!;
            }
            ApplyActionInput(action, request, user, now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToDto(dev);
    }

    public async Task<HazopDeviationDto?> AddRowAsync(HazopAddRowRequest request, string? user, CancellationToken cancellationToken = default)
    {
        var node = await _db.HazopNodes.FirstOrDefaultAsync(n => n.Id == request.HazopNodeId, cancellationToken);
        if (node == null || await IsLockedAsync(node.Id, cancellationToken)) return null;

        var maxOrder = await _db.HazopDeviations
            .Where(d => d.HazopNodeId == node.Id)
            .Select(d => (int?)d.SortOrder)
            .MaxAsync(cancellationToken) ?? 0;

        var guide = request.GuideWord == GuideWord.OtherThan ? "Other than" : request.GuideWord.ToString();
        var text = string.IsNullOrWhiteSpace(request.Deviation)
            ? $"{guide} {request.Parameter.ToString().ToLowerInvariant()}"
            : request.Deviation.Trim();

        var dev = new HazopDeviation
        {
            Id = Guid.NewGuid(),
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
            SortOrder = maxOrder + 1,
            CreatedBy = user,
            CreatedAt = DateTime.UtcNow
        };

        _db.HazopDeviations.Add(dev);
        await _db.SaveChangesAsync(cancellationToken);
        return ToDto(dev);
    }

    public async Task<bool> DeleteRowAsync(Guid deviationId, CancellationToken cancellationToken = default)
    {
        var dev = await _db.HazopDeviations.FirstOrDefaultAsync(d => d.Id == deviationId, cancellationToken);
        if (dev == null || await IsLockedAsync(dev.HazopNodeId, cancellationToken)) return false;

        _db.HazopDeviations.Remove(dev);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetStatusAsync(HazopSetStatusRequest request, string? user, CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies.FirstOrDefaultAsync(s => s.Id == request.StudyId, cancellationToken);
        if (study == null) return false;

        var now = DateTime.UtcNow;

        study.Status = request.Status;
        study.Remarks = Clean(request.Remarks) ?? study.Remarks;
        study.UpdatedBy = user;
        study.UpdatedAt = now;

        if (request.Status == HazopStatus.Approved)
        {
            study.ApprovedBy = user;
            study.ApprovedAt = now;
        }
        else
        {
            study.ApprovedBy = null;
            study.ApprovedAt = null;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Guid?> CreateRevisionAsync(Guid studyId, string? user, CancellationToken cancellationToken = default)
    {
        var source = await _db.HazopStudies.AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations).ThenInclude(d => d.Actions)
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

        if (source == null) return null;

        var maxRevision = await _db.HazopStudies
            .Where(s => s.PidDiagramId == source.PidDiagramId)
            .Select(s => (int?)s.StudyRevisionNo)
            .MaxAsync(cancellationToken) ?? source.StudyRevisionNo;

        var copy = new HazopStudy
        {
            Id = Guid.NewGuid(),
            TenantId = source.TenantId,
            PidDiagramId = source.PidDiagramId,
            PidRevisionId = source.PidRevisionId,
            PidRevisionNo = source.PidRevisionNo,
            StudyRevisionNo = maxRevision + 1,
            Title = source.Title,
            Status = HazopStatus.Draft,
            Remarks = source.Remarks,
            CreatedBy = user,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var node in source.Nodes.OrderBy(n => n.NodeNo))
        {
            var newNode = new HazopNode
            {
                Id = Guid.NewGuid(),
                TenantId = node.TenantId,
                HazopStudyId = copy.Id,
                PidEquipmentNodeId = node.PidEquipmentNodeId,
                NodeNo = node.NodeNo,
                Tag = node.Tag,
                Name = node.Name,
                EquipmentType = node.EquipmentType,
                DesignIntent = node.DesignIntent,
                DesignConditions = node.DesignConditions,
                LineNos = node.LineNos,
                IsChangedInRevision = false,
                SortOrder = node.SortOrder
            };

            foreach (var dev in node.Deviations.OrderBy(d => d.SortOrder))
            {
                newNode.Deviations.Add(CloneDeviation(dev, newNode.Id, dev.SortOrder));
            }

            copy.Nodes.Add(newNode);
        }

        _db.HazopStudies.Add(copy);
        await _db.SaveChangesAsync(cancellationToken);
        return copy.Id;
    }

    public async Task<bool> DeleteStudyAsync(Guid studyId, CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies.FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);
        if (study == null) return false;

        _db.HazopStudies.Remove(study);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ---------- helpers ----------

    private async Task<bool> IsLockedAsync(Guid hazopNodeId, CancellationToken cancellationToken)
    {
        return await _db.HazopNodes
            .Where(n => n.Id == hazopNodeId)
            .Select(n => n.HazopStudy != null && n.HazopStudy.Status == HazopStatus.Approved)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static void ApplyActionInput(HazopAction action, HazopRowSaveRequest request, string? user, DateTime now)
    {
        action.Owner = Clean(request.ActionOwner);
        action.DueDate = request.ActionDueDate;

        if (request.ActionStatus.HasValue)
        {
            var wasClosed = action.Status == HazopActionStatus.Closed;
            action.Status = request.ActionStatus.Value;

            if (action.Status == HazopActionStatus.Closed && !wasClosed)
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

        action.UpdatedBy = user;
        action.UpdatedAt = now;
    }

    private static void CloneActions(HazopDeviation source, HazopDeviation target)
    {
        foreach (var a in source.Actions.OrderBy(x => x.ActionNo))
        {
            target.Actions.Add(new HazopAction
            {
                Id = Guid.NewGuid(),
                TenantId = a.TenantId,
                HazopDeviationId = target.Id,
                ActionNo = a.ActionNo,
                Description = a.Description,
                Owner = a.Owner,
                DueDate = a.DueDate,
                Status = a.Status,
                ClosureRemarks = a.ClosureRemarks,
                ClosedAt = a.ClosedAt,
                ClosedBy = a.ClosedBy,
                CreatedBy = a.CreatedBy,
                CreatedAt = a.CreatedAt
            });
        }
    }

    private static HazopDeviation CloneDeviation(HazopDeviation d, Guid newNodeId, int sortOrder)
    {
        var copy = new HazopDeviation
        {
            Id = Guid.NewGuid(),
            TenantId = d.TenantId,
            HazopNodeId = newNodeId,
            RuleTemplateId = d.RuleTemplateId,
            GuideWord = d.GuideWord,
            Parameter = d.Parameter,
            Deviation = d.Deviation,
            Causes = d.Causes,
            Consequences = d.Consequences,
            Safeguards = d.Safeguards,
            HasMissingSafeguard = d.HasMissingSafeguard,
            MissingSafeguardNote = d.MissingSafeguardNote,
            Severity = d.Severity,
            Likelihood = d.Likelihood,
            RiskScore = d.RiskScore,
            RiskLevel = d.RiskLevel,
            RecommendedAction = d.RecommendedAction,
            IsGenerated = d.IsGenerated,
            IsReviewed = d.IsReviewed,
            IsChangedInRevision = false,
            SortOrder = sortOrder,
            CreatedBy = d.CreatedBy,
            CreatedAt = d.CreatedAt,
            UpdatedBy = d.UpdatedBy,
            UpdatedAt = d.UpdatedAt
        };

        CloneActions(d, copy);
        return copy;
    }

    private static int ClampScale(int value) => Math.Clamp(value, 1, 5);

    private static RiskLevel LevelOf(int score) =>
        score >= HighFrom ? RiskLevel.High
        : score >= MediumFrom ? RiskLevel.Medium
        : RiskLevel.Low;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static HazopNodeDto ToDto(HazopNode n) => new()
    {
        Id = n.Id,
        PidEquipmentNodeId = n.PidEquipmentNodeId,
        NodeNo = n.NodeNo,
        Tag = n.Tag,
        Name = n.Name,
        EquipmentType = n.EquipmentType,
        DesignIntent = n.DesignIntent,
        DesignConditions = n.DesignConditions,
        LineNos = n.LineNos,
        IsChangedInRevision = n.IsChangedInRevision,
        Deviations = n.Deviations
            .OrderBy(d => d.SortOrder)
            .Select(ToDto)
            .ToList()
    };

    private static HazopDeviationDto ToDto(HazopDeviation d) => new()
    {
        Id = d.Id,
        HazopNodeId = d.HazopNodeId,
        GuideWord = d.GuideWord,
        Parameter = d.Parameter,
        Deviation = d.Deviation,
        Causes = d.Causes,
        Consequences = d.Consequences,
        Safeguards = d.Safeguards,
        HasMissingSafeguard = d.HasMissingSafeguard,
        MissingSafeguardNote = d.MissingSafeguardNote,
        Severity = d.Severity,
        Likelihood = d.Likelihood,
        RiskScore = d.RiskScore,
        RiskLevel = d.RiskLevel,
        RecommendedAction = d.RecommendedAction,
        IsGenerated = d.IsGenerated,
        IsReviewed = d.IsReviewed,
        IsChangedInRevision = d.IsChangedInRevision,
        UpdatedBy = d.UpdatedBy,
        UpdatedAt = d.UpdatedAt,
        Actions = d.Actions
            .OrderBy(a => a.ActionNo)
            .Select(a => new HazopActionDto
            {
                Id = a.Id,
                HazopDeviationId = a.HazopDeviationId,
                ActionNo = a.ActionNo,
                Description = a.Description,
                Owner = a.Owner,
                DueDate = a.DueDate,
                Status = a.Status,
                ClosureRemarks = a.ClosureRemarks,
                ClosedAt = a.ClosedAt,
                ClosedBy = a.ClosedBy
            })
            .ToList()
    };
}