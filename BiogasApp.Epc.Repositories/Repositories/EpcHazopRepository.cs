using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Epc.Repositories.Repositories;

public class EpcHazopRepository : IEpcHazopRepository
{
    private const byte StatusDraft = 0;
    private const byte StatusApproved = 2;

    private readonly AppDbContext _db;

    public EpcHazopRepository(AppDbContext db)
    {
        _db = db;
    }

    // ---------- read ----------

    public async Task<IReadOnlyList<HazopStudy>> GetStudiesByDiagramAsync(
        long pidDiagramId,
        CancellationToken cancellationToken = default)
        => await _db.HazopStudies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations)
            .Where(s => s.PidDiagramId == pidDiagramId)
            .OrderByDescending(s => s.StudyRevisionNo)
            .ToListAsync(cancellationToken);

    public async Task<HazopStudy?> GetStudyAsync(
        long studyId,
        CancellationToken cancellationToken = default)
        => await _db.HazopStudies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations).ThenInclude(d => d.Actions)
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

    public async Task<HazopStudy?> GetStudyForUpdateAsync(
        long studyId,
        CancellationToken cancellationToken = default)
        => await _db.HazopStudies
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

    public async Task<HazopNode?> GetNodeAsync(
        long nodeId,
        CancellationToken cancellationToken = default)
        => await _db.HazopNodes
            .Include(n => n.HazopStudy)
            .FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);

    public async Task<HazopDeviation?> GetDeviationForUpdateAsync(
        long deviationId,
        CancellationToken cancellationToken = default)
        => await _db.HazopDeviations
            .Include(d => d.Actions)
            .Include(d => d.HazopNode).ThenInclude(n => n!.HazopStudy)
            .FirstOrDefaultAsync(d => d.Id == deviationId, cancellationToken);

    public async Task<int> GetNextDeviationSortOrderAsync(
        long hazopNodeId,
        CancellationToken cancellationToken = default)
    {
        var max = await _db.HazopDeviations
            .Where(d => d.HazopNodeId == hazopNodeId)
            .Select(d => (int?)d.SortOrder)
            .MaxAsync(cancellationToken) ?? 0;

        return max + 1;
    }

    // ---------- create / replace ----------

    public async Task<long> CreateStudyAsync(
        HazopStudy study,
        CancellationToken cancellationToken = default)
    {
        var diagram = await _db.PidDiagrams
            .AsNoTracking()
            .Where(d => d.Id == study.PidDiagramId)
            .Select(d => new { d.RevisionNo, d.DrawingNo })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("P&ID diagram not found.");

        var maxRevision = await _db.HazopStudies
            .Where(s => s.PidDiagramId == study.PidDiagramId)
            .Select(s => (int?)s.StudyRevisionNo)
            .MaxAsync(cancellationToken) ?? 0;

        study.StudyRevisionNo = maxRevision + 1;
        study.PidRevisionNo = diagram.RevisionNo;
        study.PidRevisionId = await _db.PidRevisions
            .Where(r => r.PidDiagramId == study.PidDiagramId && r.RevisionNo == diagram.RevisionNo)
            .Select(r => (long?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(study.Title))
        {
            study.Title = $"HAZOP study {diagram.DrawingNo} Rev {study.StudyRevisionNo}";
        }

        _db.HazopStudies.Add(study);
        await _db.SaveChangesAsync(cancellationToken);
        return study.Id;
    }

    public async Task<bool> ReplaceStudyContentAsync(
        long studyId,
        IReadOnlyList<HazopNode> nodes,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies
            .AsSplitQuery()
            .Include(s => s.Nodes).ThenInclude(n => n.Deviations).ThenInclude(d => d.Actions)
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

        if (study == null || study.Status == StatusApproved) return false;

        var oldNodes = study.Nodes.ToList();

        foreach (var node in nodes)
        {
            var oldNode = oldNodes.FirstOrDefault(o =>
                string.Equals(o.Tag, node.Tag, StringComparison.OrdinalIgnoreCase));
            var oldDeviations = oldNode?.Deviations.ToList() ?? new List<HazopDeviation>();

            foreach (var dev in node.Deviations)
            {
                var old = oldDeviations.FirstOrDefault(o =>
                    o.IsGenerated && o.GuideWord == dev.GuideWord && o.Parameter == dev.Parameter);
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
                node.Deviations.Add(CloneDeviation(manual, ++nextOrder));
            }

            node.IsChangedInRevision = oldNode == null || node.Deviations.Any(d => d.IsChangedInRevision);
        }

        _db.HazopNodes.RemoveRange(oldNodes);

        foreach (var node in nodes)
        {
            node.HazopStudyId = study.Id;
            _db.HazopNodes.Add(node);
        }

        study.PidRevisionNo = await _db.PidDiagrams
            .AsNoTracking()
            .Where(d => d.Id == study.PidDiagramId)
            .Select(d => d.RevisionNo)
            .FirstOrDefaultAsync(cancellationToken);

        study.Status = StatusDraft;
        study.ApprovedBy = null;
        study.ApprovedAt = null;
        study.UpdatedBy = user;
        study.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ---------- rows ----------

    public async Task<HazopDeviation> AddDeviationAsync(
        HazopDeviation deviation,
        CancellationToken cancellationToken = default)
    {
        _db.HazopDeviations.Add(deviation);
        await _db.SaveChangesAsync(cancellationToken);
        return deviation;
    }

    public async Task<bool> DeleteDeviationAsync(
        long deviationId,
        CancellationToken cancellationToken = default)
    {
        var dev = await _db.HazopDeviations
            .Include(d => d.HazopNode).ThenInclude(n => n!.HazopStudy)
            .FirstOrDefaultAsync(d => d.Id == deviationId, cancellationToken);

        if (dev == null || dev.HazopNode?.HazopStudy?.Status == StatusApproved) return false;

        _db.HazopDeviations.Remove(dev);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ---------- revision / delete ----------

    public async Task<long?> CreateRevisionAsync(
        long studyId,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var source = await _db.HazopStudies
            .AsNoTracking()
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
            TenantId = source.TenantId,
            PidDiagramId = source.PidDiagramId,
            PidRevisionId = source.PidRevisionId,
            PidRevisionNo = source.PidRevisionNo,
            StudyRevisionNo = maxRevision + 1,
            Title = source.Title,
            Status = StatusDraft,
            Remarks = source.Remarks,
            CreatedBy = user
        };

        foreach (var node in source.Nodes.OrderBy(n => n.NodeNo))
        {
            var newNode = new HazopNode
            {
                TenantId = node.TenantId,
                PidNodeId = node.PidNodeId,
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
                newNode.Deviations.Add(CloneDeviation(dev, dev.SortOrder));
            }

            copy.Nodes.Add(newNode);
        }

        _db.HazopStudies.Add(copy);
        await _db.SaveChangesAsync(cancellationToken);
        return copy.Id;
    }

    public async Task<bool> DeleteStudyAsync(
        long studyId,
        CancellationToken cancellationToken = default)
    {
        var study = await _db.HazopStudies
            .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);
        if (study == null) return false;

        _db.HazopStudies.Remove(study);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);

    // ---------- helpers ----------

    private static void CloneActions(HazopDeviation source, HazopDeviation target)
    {
        foreach (var a in source.Actions.OrderBy(x => x.ActionNo))
        {
            target.Actions.Add(new HazopAction
            {
                TenantId = a.TenantId,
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

    private static HazopDeviation CloneDeviation(HazopDeviation d, int sortOrder)
    {
        var copy = new HazopDeviation
        {
            TenantId = d.TenantId,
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
}