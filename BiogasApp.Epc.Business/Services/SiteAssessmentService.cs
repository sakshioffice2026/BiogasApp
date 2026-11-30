using System.Text.Json;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Repositories.Contracts;
using BiogasApp.Layout.Geometry;

namespace BiogasApp.Epc.Business.Site;

public class SiteAssessmentService : ISiteAssessmentService
{
    private readonly ISiteAssessmentRepository _sites;
    private readonly IProjectService _projects;

    public SiteAssessmentService(
        ISiteAssessmentRepository sites,
        IProjectService projects)
    {
        _sites = sites;
        _projects = projects;
    }

    public async Task<SiteAssessmentDto?> GetByProjectAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _sites.GetByProjectAsync(projectId, cancellationToken);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<SiteAssessmentDto> SaveAsync(
        SiteAssessmentDto dto,
        string? savedBy = null,
        CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetByIdAsync(dto.ProjectId, cancellationToken)
            ?? throw new InvalidOperationException($"Project {dto.ProjectId} was not found.");

        var plot = dto.PlotCorners.Select(p => new Point2D(p.X, p.Y)).ToList();
        var area = 0d;

        if (plot.Count > 0)
        {
            var errors = PlotValidator.Validate(plot);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(string.Join(" ", errors));
            }

            if (dto.GateEdgeIndex < 0 || dto.GateEdgeIndex >= plot.Count)
            {
                throw new InvalidOperationException("The gate edge does not exist on the plot.");
            }

            var edgeLength = plot[dto.GateEdgeIndex].DistanceTo(plot[(dto.GateEdgeIndex + 1) % plot.Count]);
            if ((double)dto.GateOffsetM > edgeLength)
            {
                throw new InvalidOperationException("The gate offset is longer than the gate edge.");
            }

            area = PolygonOps.Area(plot);
        }

        foreach (var receptor in dto.Receptors)
        {
            if (!Enum.IsDefined(typeof(EpcReceptorType), receptor.ReceptorType))
            {
                throw new InvalidOperationException("A receptor has an invalid type.");
            }
        }

        foreach (var zone in dto.NoBuildZones)
        {
            if (!Enum.IsDefined(typeof(EpcNoBuildReason), zone.Reason))
            {
                throw new InvalidOperationException("A no-build zone has an invalid reason.");
            }

            if (zone.Polygon.Count < 3)
            {
                throw new InvalidOperationException("A no-build zone needs at least 3 points.");
            }
        }

        var entity = await _sites.GetByProjectForUpdateAsync(dto.ProjectId, cancellationToken);
        var isNew = entity is null;

        entity ??= new SiteAssessment
        {
            ProjectId = dto.ProjectId,
            CreatedBy = savedBy
        };

        entity.Name = string.IsNullOrWhiteSpace(dto.Name) ? $"{project.Name} Site" : dto.Name.Trim();
        entity.Latitude = dto.Latitude;
        entity.Longitude = dto.Longitude;
        entity.PlotCornersJson = JsonSerializer.Serialize(dto.PlotCorners);
        entity.PlotAreaM2 = Math.Round((decimal)area, 2);
        entity.GateEdgeIndex = dto.GateEdgeIndex;
        entity.GateOffsetM = dto.GateOffsetM;
        entity.NorthAngleDeg = dto.NorthAngleDeg;
        entity.WindFromDeg = dto.WindFromDeg;
        entity.SlopeDirectionDeg = dto.SlopeDirectionDeg;
        entity.PowerSideDeg = dto.PowerSideDeg;
        entity.GasOfftakeSideDeg = dto.GasOfftakeSideDeg;
        entity.Notes = dto.Notes;
        entity.UpdatedAt = isNew ? null : DateTime.UtcNow;

        _sites.ReplaceReceptors(entity, dto.Receptors.Select(r => ToEntity(r, dto)).ToList());
        _sites.ReplaceNoBuildZones(entity, dto.NoBuildZones.Select(ToEntity).ToList());

        if (isNew)
        {
            await _sites.AddAsync(entity, cancellationToken);
        }

        await _sites.SaveChangesAsync(cancellationToken);

        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(
        long projectId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _sites.GetByProjectForUpdateAsync(projectId, cancellationToken);
        if (entity is null) return false;

        _sites.Remove(entity);
        await _sites.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static SiteReceptor ToEntity(SiteReceptorDto dto, SiteAssessmentDto site)
    {
        var distance = dto.DistanceFromPlotM;
        var hasOrigin = site.Latitude != 0 || site.Longitude != 0;

        if (distance <= 0 && hasOrigin)
        {
            distance = Math.Round((decimal)GeoProjection.HaversineMetres(
                (double)site.Latitude,
                (double)site.Longitude,
                (double)dto.Latitude,
                (double)dto.Longitude), 2);
        }

        return new SiteReceptor
        {
            ReceptorType = (EpcReceptorType)dto.ReceptorType,
            Name = dto.Name,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            DistanceFromPlotM = distance,
            Source = Enum.IsDefined(typeof(EpcReceptorSource), dto.Source)
                ? (EpcReceptorSource)dto.Source
                : EpcReceptorSource.UserAdded,
            IsConfirmed = dto.IsConfirmed
        };
    }

    private static SiteNoBuildZone ToEntity(SiteNoBuildZoneDto dto) => new()
    {
        Reason = (EpcNoBuildReason)dto.Reason,
        PolygonJson = JsonSerializer.Serialize(dto.Polygon),
        Notes = dto.Notes
    };

    private static List<SitePointDto> ReadPoints(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            return JsonSerializer.Deserialize<List<SitePointDto>>(json) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    private static SiteAssessmentDto ToDto(SiteAssessment entity) => new()
    {
        Id = entity.Id,
        ProjectId = entity.ProjectId,
        Name = entity.Name,
        Latitude = entity.Latitude,
        Longitude = entity.Longitude,
        PlotCorners = ReadPoints(entity.PlotCornersJson),
        PlotAreaM2 = entity.PlotAreaM2,
        GateEdgeIndex = entity.GateEdgeIndex,
        GateOffsetM = entity.GateOffsetM,
        NorthAngleDeg = entity.NorthAngleDeg,
        WindFromDeg = entity.WindFromDeg,
        SlopeDirectionDeg = entity.SlopeDirectionDeg,
        PowerSideDeg = entity.PowerSideDeg,
        GasOfftakeSideDeg = entity.GasOfftakeSideDeg,
        Notes = entity.Notes,
        CreatedBy = entity.CreatedBy,
        Receptors = entity.Receptors.Select(r => new SiteReceptorDto
        {
            Id = r.Id,
            ReceptorType = (int)r.ReceptorType,
            ReceptorTypeName = r.ReceptorType.ToString(),
            Name = r.Name,
            Latitude = r.Latitude,
            Longitude = r.Longitude,
            DistanceFromPlotM = r.DistanceFromPlotM,
            Source = (int)r.Source,
            IsConfirmed = r.IsConfirmed
        }).ToList(),
        NoBuildZones = entity.NoBuildZones.Select(z => new SiteNoBuildZoneDto
        {
            Id = z.Id,
            Reason = (int)z.Reason,
            ReasonName = z.Reason.ToString(),
            Polygon = ReadPoints(z.PolygonJson),
            Notes = z.Notes
        }).ToList()
    };
}
