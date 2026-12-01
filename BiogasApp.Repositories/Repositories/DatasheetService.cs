using BiogasApp.Database;
using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Repositories.Repositories;

public class DatasheetService : IDatasheetService
{
    private readonly ApplicationDbContext _db;
    private readonly IReadOnlyDictionary<DatasheetSourceSystem, IDatasheetSourceAdapter> _adapters;

    public DatasheetService(ApplicationDbContext db, IEnumerable<IDatasheetSourceAdapter> adapters)
    {
        _db = db;
        _adapters = adapters.ToDictionary(a => a.SourceSystem);
    }

    // ------------------------------------------------------------------ register

    public async Task<CommonDatasheetWorkspaceDto?> GetWorkspaceAsync(
        DatasheetSourceSystem system,
        string projectId,
        CancellationToken cancellationToken = default)
    {
        if (!_adapters.TryGetValue(system, out var adapter))
        {
            return null;
        }

        var workspace = await adapter.GetWorkspaceAsync(projectId, cancellationToken);
        if (workspace is null)
        {
            return null;
        }

        var records = await _db.Datasheets.AsNoTracking()
            .Where(d => d.SourceSystem == system && d.SourceProjectId == workspace.SourceProjectId)
            .ToListAsync(cancellationToken);

        var byId = records.ToDictionary(r => r.SourceEquipmentId);
        var byTag = records
            .GroupBy(r => r.Tag, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var item in workspace.Items)
        {
            // EPC equipment ids change when a proposal is recalculated, so fall back to the tag.
            if (!byId.TryGetValue(item.SourceEquipmentId, out var record)
                && !byTag.TryGetValue(item.Tag, out record))
            {
                continue;
            }

            item.DatasheetId = record.Id;
            item.Status = record.Status;
            item.CurrentRevisionNo = record.CurrentRevisionNo;
        }

        return workspace;
    }

    // ------------------------------------------------------------------ editor

    public async Task<CommonDatasheetDto?> GetDatasheetAsync(
        DatasheetSourceSystem system,
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken = default)
    {
        if (!_adapters.TryGetValue(system, out var adapter))
        {
            return null;
        }

        var generated = await adapter.GetGeneratedAsync(projectId, equipmentId, cancellationToken);
        if (generated is null)
        {
            return null;
        }

        var record = await FindRecordAsync(system, generated.SourceProjectId, equipmentId, generated.Tag, track: false, cancellationToken);
        if (record is null)
        {
            return generated;
        }

        generated.DatasheetId = record.Id;
        generated.Status = record.Status;
        generated.CurrentRevisionNo = record.CurrentRevisionNo;

        generated.Revisions = record.Revisions
            .OrderByDescending(r => r.RevisionNo)
            .Select(r => new CommonDatasheetRevisionDto
            {
                RevisionNo = r.RevisionNo,
                Status = r.Status,
                Remarks = r.Remarks,
                CreatedBy = r.CreatedBy,
                CreatedAt = r.CreatedAt,
                Approvals = r.Approvals
                    .OrderBy(a => a.DecidedAt)
                    .Select(a => new CommonDatasheetApprovalDto
                    {
                        Decision = a.Decision,
                        Comments = a.Comments,
                        DecidedBy = a.DecidedBy,
                        DecidedAt = a.DecidedAt
                    })
                    .ToList()
            })
            .ToList();

        var latest = record.Revisions.FirstOrDefault(r => r.RevisionNo == record.CurrentRevisionNo);
        if (latest is not null)
        {
            var saved = await _db.DatasheetFieldValues.AsNoTracking()
                .Where(f => f.DatasheetRevisionId == latest.Id)
                .OrderBy(f => f.Group).ThenBy(f => f.SortOrder)
                .ToListAsync(cancellationToken);

            generated.Fields = saved.Select(f => new CommonDatasheetFieldDto
            {
                Group = f.Group,
                Key = f.Key,
                Label = f.Label,
                Value = f.Value,
                Unit = f.Unit,
                SortOrder = f.SortOrder,
                Source = f.Source,
                BasisRef = f.BasisRef
            }).ToList();
        }

        if (record.VendorData is not null)
        {
            var v = record.VendorData;
            generated.Vendor = new CommonDatasheetVendorDto
            {
                VendorName = v.VendorName,
                QuoteRef = v.QuoteRef,
                Make = v.Make,
                Model = v.Model,
                Material = v.Material,
                WeightKg = v.WeightKg,
                Price = v.Price,
                Currency = v.Currency,
                DeliveryWeeks = v.DeliveryWeeks,
                Remarks = v.Remarks
            };
        }

        return generated;
    }

    // ------------------------------------------------------------------ save

    public async Task<CommonDatasheetDto?> SaveAsync(
        SaveCommonDatasheetRequest request,
        string? user,
        CancellationToken cancellationToken = default)
    {
        if (!_adapters.TryGetValue(request.SourceSystem, out var adapter))
        {
            return null;
        }

        // The source adapter confirms the equipment exists and supplies the header.
        var source = await adapter.GetGeneratedAsync(request.SourceProjectId, request.SourceEquipmentId, cancellationToken);
        if (source is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var record = await FindRecordAsync(request.SourceSystem, source.SourceProjectId, request.SourceEquipmentId, source.Tag, track: true, cancellationToken);

        if (record is null)
        {
            record = new Datasheet
            {
                Id = Guid.NewGuid(),
                SourceSystem = request.SourceSystem,
                SourceProjectId = source.SourceProjectId,
                SourceEquipmentId = request.SourceEquipmentId,
                CreatedBy = user,
                CreatedAt = now
            };
            _db.Datasheets.Add(record);
        }

        // Keep the header in step with the source (tag, name, and the current equipment id).
        record.SourceEquipmentId = request.SourceEquipmentId;
        record.Tag = source.Tag;
        record.Name = source.Name;
        record.EquipmentType = source.EquipmentType;
        record.Quantity = source.Quantity;
        record.UpdatedBy = user;
        record.UpdatedAt = now;

        var latest = record.Revisions.FirstOrDefault(r => r.RevisionNo == record.CurrentRevisionNo);
        DatasheetRevision revision;

        if (latest is not null && latest.Status == DatasheetStatus.Draft)
        {
            // Update the open draft in place instead of creating a revision on every save.
            revision = latest;
            var oldFields = await _db.DatasheetFieldValues
                .Where(f => f.DatasheetRevisionId == revision.Id)
                .ToListAsync(cancellationToken);
            _db.DatasheetFieldValues.RemoveRange(oldFields);
        }
        else
        {
            // Earlier revisions that never got approved are superseded by the new one.
            foreach (var r in record.Revisions.Where(r => r.Status == DatasheetStatus.InReview || r.Status == DatasheetStatus.Rejected))
            {
                r.Status = DatasheetStatus.Superseded;
            }

            revision = new DatasheetRevision
            {
                Id = Guid.NewGuid(),
                DatasheetId = record.Id,
                RevisionNo = record.CurrentRevisionNo + 1,
                CreatedAt = now
            };
            _db.DatasheetRevisions.Add(revision);
            record.CurrentRevisionNo = revision.RevisionNo;
        }

        revision.Status = DatasheetStatus.Draft;
        revision.Remarks = Clip(request.Remarks, 500);
        revision.CreatedBy = user;
        record.Status = DatasheetStatus.Draft;

        var order = 0;
        foreach (var f in request.Fields.Where(f => !string.IsNullOrWhiteSpace(f.Key)))
        {
            _db.DatasheetFieldValues.Add(new DatasheetFieldValue
            {
                Id = Guid.NewGuid(),
                DatasheetRevisionId = revision.Id,
                Group = f.Group,
                Key = Clip(f.Key.Trim(), 100)!,
                Label = Clip(string.IsNullOrWhiteSpace(f.Label) ? f.Key.Trim() : f.Label.Trim(), 200)!,
                Value = Clip(f.Value, 1000),
                Unit = Clip(f.Unit, 30),
                SortOrder = f.SortOrder != 0 ? f.SortOrder : order,
                Source = f.Source,
                BasisRef = Clip(f.BasisRef, 300)
            });
            order++;
        }

        if (request.Vendor is not null)
        {
            var vendor = record.VendorData;
            if (vendor is null)
            {
                vendor = new DatasheetVendorData { Id = Guid.NewGuid(), DatasheetId = record.Id };
                _db.DatasheetVendorData.Add(vendor);
            }

            var v = request.Vendor;
            vendor.VendorName = Clip(v.VendorName, 150);
            vendor.QuoteRef = Clip(v.QuoteRef, 100);
            vendor.Make = Clip(v.Make, 150);
            vendor.Model = Clip(v.Model, 150);
            vendor.Material = Clip(v.Material, 150);
            vendor.WeightKg = v.WeightKg;
            vendor.Price = v.Price;
            vendor.Currency = Clip(v.Currency, 10);
            vendor.DeliveryWeeks = v.DeliveryWeeks;
            vendor.Remarks = Clip(v.Remarks, 500);
            vendor.UpdatedBy = user;
            vendor.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return await GetDatasheetAsync(request.SourceSystem, request.SourceProjectId, request.SourceEquipmentId, cancellationToken);
    }

    // ------------------------------------------------------------------ approvals

    public async Task DecideAsync(
        DecideCommonDatasheetRequest request,
        string? user,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.Datasheets
            .Include(d => d.Revisions)
            .FirstOrDefaultAsync(d => d.Id == request.DatasheetId, cancellationToken)
            ?? throw new InvalidOperationException("Datasheet not found.");

        var revision = record.Revisions.FirstOrDefault(r => r.RevisionNo == request.RevisionNo)
            ?? throw new InvalidOperationException("Revision not found.");

        if (revision.RevisionNo != record.CurrentRevisionNo)
        {
            throw new InvalidOperationException("Only the latest revision can be submitted or decided.");
        }

        switch (request.Decision)
        {
            case DatasheetApprovalDecision.Submitted:
                if (revision.Status != DatasheetStatus.Draft)
                    throw new InvalidOperationException("Only a draft revision can be submitted for review.");
                revision.Status = DatasheetStatus.InReview;
                break;

            case DatasheetApprovalDecision.Approved:
                if (revision.Status != DatasheetStatus.InReview)
                    throw new InvalidOperationException("Only a revision in review can be approved.");
                foreach (var r in record.Revisions.Where(r => r.Status == DatasheetStatus.Approved))
                {
                    r.Status = DatasheetStatus.Superseded;
                }
                revision.Status = DatasheetStatus.Approved;
                break;

            case DatasheetApprovalDecision.Rejected:
                if (revision.Status != DatasheetStatus.InReview)
                    throw new InvalidOperationException("Only a revision in review can be rejected.");
                revision.Status = DatasheetStatus.Rejected;
                break;
        }

        record.Status = revision.Status;
        record.UpdatedBy = user;
        record.UpdatedAt = DateTime.UtcNow;

        _db.DatasheetApprovals.Add(new DatasheetApproval
        {
            Id = Guid.NewGuid(),
            DatasheetRevisionId = revision.Id,
            Decision = request.Decision,
            Comments = Clip(request.Comments, 1000),
            DecidedBy = user,
            DecidedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<Datasheet?> FindRecordAsync(
        DatasheetSourceSystem system,
        string projectId,
        string equipmentId,
        string tag,
        bool track,
        CancellationToken cancellationToken)
    {
        IQueryable<Datasheet> query = _db.Datasheets
            .Include(d => d.Revisions).ThenInclude(r => r.Approvals)
            .Include(d => d.VendorData);

        if (!track)
        {
            query = query.AsNoTracking();
        }

        query = query.Where(d => d.SourceSystem == system && d.SourceProjectId == projectId);

        var record = await query.FirstOrDefaultAsync(d => d.SourceEquipmentId == equipmentId, cancellationToken);
        if (record is not null)
        {
            return record;
        }

        // The equipment id may have changed (EPC recalculation): match by tag.
        return await query.FirstOrDefaultAsync(d => d.Tag == tag, cancellationToken);
    }

    private static string? Clip(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var v = value.Trim();
        return v.Length <= max ? v : v.Substring(0, max);
    }
}
