using System.ComponentModel.DataAnnotations;

namespace BiogasApp.Epc.Model.DTOs;

public class SiteAssessmentDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(-90, 90)]
    public decimal Latitude { get; set; }

    [Range(-180, 180)]
    public decimal Longitude { get; set; }

    public List<SitePointDto> PlotCorners { get; set; } = new();

    public decimal PlotAreaM2 { get; set; }

    [Range(0, int.MaxValue)]
    public int GateEdgeIndex { get; set; }

    [Range(0, 100000)]
    public decimal GateOffsetM { get; set; }

    [Range(0, 360)]
    public decimal NorthAngleDeg { get; set; }

    [Range(0, 360)]
    public decimal? WindFromDeg { get; set; }

    [Range(0, 360)]
    public decimal? SlopeDirectionDeg { get; set; }

    [Range(0, 360)]
    public decimal? PowerSideDeg { get; set; }


    [Range(0, 360)]
    public decimal? GasOfftakeSideDeg { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public string? CreatedBy { get; set; }

    public List<SiteReceptorDto> Receptors { get; set; } = new();

    public List<SiteNoBuildZoneDto> NoBuildZones { get; set; } = new();
}

public class SitePointDto
{
    public double X { get; set; }

    public double Y { get; set; }
}

public class SiteReceptorDto
{
    public long Id { get; set; }

    public int ReceptorType { get; set; }

    public string ReceptorTypeName { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Name { get; set; }

    [Range(-90, 90)]
    public decimal Latitude { get; set; }

    [Range(-180, 180)]
    public decimal Longitude { get; set; }

    public decimal DistanceFromPlotM { get; set; }

    public int Source { get; set; }

    public bool IsConfirmed { get; set; }
}

public class SiteNoBuildZoneDto
{
    public long Id { get; set; }

    public int Reason { get; set; }

    public string ReasonName { get; set; } = string.Empty;

    public List<SitePointDto> Polygon { get; set; } = new();

    [StringLength(500)]
    public string? Notes { get; set; }
}
