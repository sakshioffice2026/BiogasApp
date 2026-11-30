using BiogasApp.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Layout.Geometry;
using BiogasApp.Layout.Models;
using BiogasApp.Layout.Output;
using BiogasApp.Layout.Placement;
using BiogasApp.Model.DTOs;

namespace BiogasApp.Epc.Business.Layout;

public static class EpcLayoutEditorMapper
{
    public static LayoutDto ToLayoutDto(
        long projectId,
        long layoutId,
        int versionNo,
        string origin,
        int ruleSetVersion,
        string? createdBy,
        DateTime createdAt,
        LayoutInput input,
        LayoutResult result,
        IReadOnlyList<RoadSegment> roads)
    {
        return new LayoutDto
        {
            Id = EpcIdCodec.EncodeOrNull(layoutId > 0 ? layoutId : null),
            ProjectId = EpcIdCodec.Encode(projectId),
            SimulationRunId = Guid.Empty,
            VersionNo = versionNo,
            Origin = origin,
            RuleSetId = null,
            RuleSetVersion = ruleSetVersion,
            IsDraft = true,
            GatePoint = new PointDto { X = result.GatePoint.X, Y = result.GatePoint.Y },
            CreatedBy = createdBy,
            CreatedAt = createdAt,
            Items = result.Items.Select(i => new LayoutItemDto
            {
                EquipmentItemId = i.EquipmentId,
                InstanceNo = i.InstanceNo,
                Tag = i.Tag,
                Name = i.Name,
                Zone = i.Zone.ToString(),
                Shape = i.Shape.ToString(),
                X = i.X,
                Y = i.Y,
                RotationDeg = i.RotationDeg,
                WidthM = i.WidthM,
                LengthM = i.LengthM,
                IsLocked = i.IsLocked
            }).ToList(),
            Warnings = result.Warnings.Select(w => new LayoutWarningDto
            {
                Code = w.Code,
                Message = w.Message,
                RuleStatus = w.RuleStatus?.ToString(),
                SourceNote = w.SourceNote,
                EquipmentItemId = w.EquipmentId,
                InstanceNo = w.InstanceNo,
                OtherEquipmentItemId = w.OtherEquipmentId,
                ActualDistanceM = w.ActualDistanceM,
                RequiredDistanceM = w.RequiredDistanceM
            }).ToList(),
            Roads = roads.Select(r => new LayoutRoadDto
            {
                Kind = r.Kind.ToString(),
                WidthM = r.WidthM,
                Points = r.Points.Select(p => new PointDto { X = p.X, Y = p.Y }).ToList()
            }).ToList(),
            SvgMarkup = SvgPreviewBuilder.Build(input, result, roads)
        };
    }

    public static List<PlacedItem> ToPlaced(IEnumerable<LayoutItemDto> items, LayoutInput input)
    {
        var byId = input.Equipment.ToDictionary(e => e.Id);

        return items.Select(i =>
        {
            byId.TryGetValue(i.EquipmentItemId, out var e);
            return new PlacedItem
            {
                EquipmentId = i.EquipmentItemId,
                InstanceNo = i.InstanceNo,
                Tag = i.Tag,
                Name = i.Name,
                HazardClass = e?.HazardClass ?? HazardClass.Other,
                Zone = Enum.TryParse<EquipmentZone>(i.Zone, true, out var zone) ? zone : EquipmentZone.Process,
                Shape = Enum.TryParse<EquipmentShape>(i.Shape, true, out var shape) ? shape : EquipmentShape.Rectangle,
                X = i.X,
                Y = i.Y,
                WidthM = i.WidthM,
                LengthM = i.LengthM,
                RotationDeg = i.RotationDeg,
                IsLocked = i.IsLocked,
                NeedsRoadAccess = e?.NeedsRoadAccess ?? true
            };
        }).ToList();
    }

    public static List<EquipmentItemDto> ToEquipmentDtos(long projectId, LayoutInput input)
    {
        var projectKey = EpcIdCodec.Encode(projectId);

        return input.Equipment.Select(e => new EquipmentItemDto
        {
            Id = e.Id,
            ProjectId = projectKey,
            Tag = e.Tag,
            Name = e.Name,
            HazardClass = e.HazardClass.ToString(),
            Zone = e.Zone.ToString(),
            Shape = e.Shape.ToString(),
            WidthM = e.WidthM,
            LengthM = e.LengthM,
            DiameterM = e.DiameterM > 0 ? e.DiameterM : null,
            HeightM = null,
            SizeSource = "Simulation",
            Quantity = e.Quantity,
            IsEnabled = true,
            IsCustom = false,
            AllowRotation = e.AllowRotation,
            NeedsRoadAccess = e.NeedsRoadAccess
        }).ToList();
    }

    public static SiteDto ToSiteDto(SiteAssessmentDto site)
    {
        var latLon = new List<LatLonDto>();
        if (site.Latitude != 0 || site.Longitude != 0)
        {
            var projection = new GeoProjection((double)site.Latitude, (double)site.Longitude);
            latLon = site.PlotCorners
                .Select(p =>
                {
                    var ll = projection.ToLatLon(new Point2D(p.X, p.Y));
                    return new LatLonDto { Lat = ll.Lat, Lon = ll.Lon };
                })
                .ToList();
        }
        return new SiteDto
        {
            ProjectId = EpcIdCodec.Encode(site.ProjectId),
            Latitude = (double)site.Latitude,
            Longitude = (double)site.Longitude,
            InputMode = "Map",
            PlotCorners = site.PlotCorners.Select(p => new PointDto { X = p.X, Y = p.Y }).ToList(),
            PlotCornersLatLon = latLon,
            PlotAreaM2 = (double)site.PlotAreaM2,
            GateEdgeIndex = site.GateEdgeIndex,
            GateOffsetM = (double)site.GateOffsetM,
            NorthAngleDeg = (double)site.NorthAngleDeg,
            WindFromDeg = (double?)site.WindFromDeg,
            SlopeDirectionDeg = (double?)site.SlopeDirectionDeg,
            PowerSideDeg = (double?)site.PowerSideDeg,
            Notes = site.Notes,
            GasOfftakeSideDeg = (double?)site.GasOfftakeSideDeg,
            NoBuildZones = site.NoBuildZones.Select(z => new NoBuildZoneDto
            {
                Id = EpcIdCodec.EncodeOrNull(z.Id),
                Reason = z.ReasonName,
                Polygon = z.Polygon.Select(p => new PointDto { X = p.X, Y = p.Y }).ToList(),
                Notes = z.Notes
            }).ToList(),
            Receptors = site.Receptors.Select(r => new ReceptorDto
            {
                Id = EpcIdCodec.EncodeOrNull(r.Id),
                Type = r.ReceptorTypeName,
                Name = r.Name,
                Latitude = (double)r.Latitude,
                Longitude = (double)r.Longitude,
                DistanceFromPlotM = (double)r.DistanceFromPlotM,
                Source = r.Source == 1 ? "MapData" : "UserAdded",
                IsConfirmed = r.IsConfirmed
            }).ToList()
        };
    }

    public static SiteAssessmentDto ToSiteAssessment(SiteDto dto, long projectId, string name)
    {
        return new SiteAssessmentDto
        {
            ProjectId = projectId,
            Name = name,
            Latitude = (decimal)dto.Latitude,
            Longitude = (decimal)dto.Longitude,
            PlotCorners = dto.PlotCorners.Select(p => new SitePointDto { X = p.X, Y = p.Y }).ToList(),
            GateEdgeIndex = dto.GateEdgeIndex,
            GateOffsetM = (decimal)dto.GateOffsetM,
            NorthAngleDeg = (decimal)dto.NorthAngleDeg,
            WindFromDeg = (decimal?)dto.WindFromDeg,
            SlopeDirectionDeg = (decimal?)dto.SlopeDirectionDeg,
            PowerSideDeg = (decimal?)dto.PowerSideDeg,
            GasOfftakeSideDeg = (decimal?)dto.GasOfftakeSideDeg,
            Notes = dto.Notes,
            Receptors = dto.Receptors.Select(r => new SiteReceptorDto
            {
                ReceptorType = ReceptorTypeOf(r.Type),
                Name = r.Name,
                Latitude = (decimal)r.Latitude,
                Longitude = (decimal)r.Longitude,
                DistanceFromPlotM = (decimal)r.DistanceFromPlotM,
                Source = string.Equals(r.Source, "MapData", StringComparison.OrdinalIgnoreCase) ? 1 : 2,
                IsConfirmed = r.IsConfirmed
            }).ToList(),
            NoBuildZones = dto.NoBuildZones.Select(z => new SiteNoBuildZoneDto
            {
                Reason = NoBuildReasonOf(z.Reason),
                Polygon = z.Polygon.Select(p => new SitePointDto { X = p.X, Y = p.Y }).ToList(),
                Notes = z.Notes
            }).ToList()
        };
    }

    private static int ReceptorTypeOf(string? type)
        => Enum.TryParse<BiogasApp.Epc.Database.Enums.EpcReceptorType>(type, true, out var value)
            ? (int)value
            : (int)BiogasApp.Epc.Database.Enums.EpcReceptorType.Other;

    private static int NoBuildReasonOf(string? reason)
        => Enum.TryParse<BiogasApp.Epc.Database.Enums.EpcNoBuildReason>(reason, true, out var value)
            ? (int)value
            : (int)BiogasApp.Epc.Database.Enums.EpcNoBuildReason.Other;
}
