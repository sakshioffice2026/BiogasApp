using BiogasApp.Database.Enums;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Layout.Geometry;
using BiogasApp.Layout.Models;

namespace BiogasApp.Epc.Business.Layout;

public sealed record EpcLayoutInputResult(
    LayoutInput Input,
    IReadOnlyDictionary<Guid, long> EquipmentIds);

public static class EpcLayoutInputBuilder
{
    private const double MinSizeM = 1.0;

    private sealed record UnitProfile(
        HazardClass HazardClass,
        EquipmentZone Zone,
        double WidthM,
        double LengthM,
        bool NeedsRoadAccess);

    public static EpcLayoutInputResult Build(SiteAssessmentDto site, ProposalDto proposal)
    {
        if (site.PlotCorners.Count < 3)
        {
            throw new InvalidOperationException("Add at least 3 plot corner points to the site before generating a layout.");
        }

        if (proposal.Equipment.Count == 0)
        {
            throw new InvalidOperationException("The project has no calculated equipment. Calculate it before generating a layout.");
        }

        var map = new Dictionary<Guid, long>();
        var input = new LayoutInput
        {
            PlotCorners = site.PlotCorners.Select(p => new Point2D(p.X, p.Y)).ToList(),
            GateEdgeIndex = site.GateEdgeIndex,
            GateOffsetM = (double)site.GateOffsetM,
            NorthAngleDeg = (double)site.NorthAngleDeg,
            WindFromDeg = (double?)site.WindFromDeg,
            SlopeDirectionDeg = (double?)site.SlopeDirectionDeg,
            PowerSideDeg = (double?)site.PowerSideDeg,
            GasOfftakeSideDeg = (double?)site.GasOfftakeSideDeg
        };

        foreach (var item in proposal.Equipment.OrderBy(e => e.SequenceNo).ThenBy(e => e.TagNo))
        {
            var id = ToGuid(item.Id);
            map[id] = item.Id;
            input.Equipment.Add(ToInput(id, item));
        }

        input.NoBuildZones = site.NoBuildZones
            .Where(z => z.Polygon.Count >= 3)
            .Select(z => new NoBuildInput(
                (NoBuildReason)z.Reason,
                z.Polygon.Select(p => new Point2D(p.X, p.Y)).ToList(),
                z.Notes))
            .ToList();

        if (site.Latitude != 0 || site.Longitude != 0)
        {
            var projection = new GeoProjection((double)site.Latitude, (double)site.Longitude);

            input.Receptors = site.Receptors
                .Select(r => new ReceptorInput(
                    (ReceptorType)r.ReceptorType,
                    r.Name,
                    projection.ToMetres((double)r.Latitude, (double)r.Longitude),
                    (double)r.DistanceFromPlotM))
                .ToList();
        }

        return new EpcLayoutInputResult(input, map);
    }

    public static Guid ToGuid(long equipmentId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(equipmentId).CopyTo(bytes, 0);
        "EPCEQUIP"u8.CopyTo(bytes.AsSpan(8));
        return new Guid(bytes);
    }

    private static EquipmentInput ToInput(Guid id, EquipmentDto item)
    {
        var type = (UnitOperationType)item.UnitType;
        var profile = ProfileOf(type);

        var diameter = Param(item, "DiameterM");
        var length = Param(item, "LengthM");
        var width = Param(item, "WidthM");
        var area = Param(item, "AreaPerUnitM2");
        var quantity = Math.Max(1, (int)Math.Ceiling(Param(item, "Units")));

        var shape = EquipmentShape.Rectangle;

        if (length > 0 && width > 0)
        {
            diameter = 0;
        }
        else if (diameter > 0)
        {
            shape = EquipmentShape.Circle;
            diameter = Math.Max(diameter, MinSizeM);
            width = diameter;
            length = diameter;
        }
        else if (area > 0)
        {
            width = Math.Sqrt(area);
            length = width;
        }
        else
        {
            width = profile.WidthM;
            length = profile.LengthM;
        }

        return new EquipmentInput(
            id,
            item.TagNo,
            NameOf(type),
            profile.HazardClass,
            profile.Zone,
            shape,
            Math.Max(width, MinSizeM),
            Math.Max(length, MinSizeM),
            shape == EquipmentShape.Circle ? diameter : 0,
            quantity,
            true,
            profile.NeedsRoadAccess);
    }

    private static double Param(EquipmentDto item, string key)
        => item.Parameters.TryGetValue(key, out var value) ? (double)value : 0d;

    private static string NameOf(UnitOperationType type)
        => System.Text.RegularExpressions.Regex.Replace(type.ToString(), "(?<=[a-z])(?=[A-Z])", " ");

    private static UnitProfile ProfileOf(UnitOperationType type) => type switch
    {
        UnitOperationType.ScreenChamber => new(HazardClass.Tank, EquipmentZone.Dirty, 2, 4, true),
        UnitOperationType.OilGreaseTrap => new(HazardClass.Tank, EquipmentZone.Dirty, 3, 6, true),
        UnitOperationType.DafApiSeparator => new(HazardClass.Tank, EquipmentZone.Dirty, 4, 8, true),
        UnitOperationType.Equalization => new(HazardClass.Tank, EquipmentZone.Dirty, 8, 10, false),
        UnitOperationType.SludgeThickener => new(HazardClass.Tank, EquipmentZone.Dirty, 5, 5, false),
        UnitOperationType.FilterPress => new(HazardClass.Building, EquipmentZone.Dirty, 6, 8, true),
        UnitOperationType.ChemicalDosing => new(HazardClass.Building, EquipmentZone.Process, 4, 5, true),
        UnitOperationType.PhNeutralization => new(HazardClass.Tank, EquipmentZone.Process, 4, 4, false),
        UnitOperationType.CoagulationFlocculation => new(HazardClass.Tank, EquipmentZone.Process, 4, 8, false),
        UnitOperationType.PrimaryClarifier => new(HazardClass.Tank, EquipmentZone.Process, 8, 8, false),
        UnitOperationType.AnaerobicReactor => new(HazardClass.Tank, EquipmentZone.Process, 10, 10, true),
        UnitOperationType.Aeration => new(HazardClass.Tank, EquipmentZone.Process, 8, 12, false),
        UnitOperationType.Mbbr => new(HazardClass.Tank, EquipmentZone.Process, 6, 8, false),
        UnitOperationType.SecondaryClarifier => new(HazardClass.Tank, EquipmentZone.Process, 8, 8, false),
        UnitOperationType.PressureSandFilter => new(HazardClass.Other, EquipmentZone.Clean, 3, 3, false),
        UnitOperationType.ActivatedCarbonFilter => new(HazardClass.Other, EquipmentZone.Clean, 3, 3, true),
        UnitOperationType.Softener => new(HazardClass.Other, EquipmentZone.Clean, 3, 3, true),
        UnitOperationType.UltraFiltration => new(HazardClass.Building, EquipmentZone.Clean, 5, 8, false),
        UnitOperationType.ReverseOsmosis => new(HazardClass.Building, EquipmentZone.Clean, 6, 10, false),
        UnitOperationType.Disinfection => new(HazardClass.Tank, EquipmentZone.Clean, 3, 5, false),
        UnitOperationType.MultiEffectEvaporator => new(HazardClass.Other, EquipmentZone.Process, 8, 15, true),
        UnitOperationType.AtfdCrystallizer => new(HazardClass.Building, EquipmentZone.Process, 8, 10, true),
        _ => new(HazardClass.Other, EquipmentZone.Process, 5, 5, false)
    };
}
