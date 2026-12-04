using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class SiteAssessment : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public long ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public string PlotCornersJson { get; set; } = "[]";

    public decimal PlotAreaM2 { get; set; }

    public int GateEdgeIndex { get; set; }

    public decimal GateOffsetM { get; set; }

    public decimal NorthAngleDeg { get; set; }

    public decimal? WindFromDeg { get; set; }

    public decimal? SlopeDirectionDeg { get; set; }

    public decimal? PowerSideDeg { get; set; }


    public decimal? GasOfftakeSideDeg { get; set; }

    public string? Notes { get; set; }

    public string? CreatedBy { get; set; }

    public Project? Project { get; set; }

    public ICollection<SiteReceptor> Receptors { get; set; } = new List<SiteReceptor>();

    public ICollection<SiteNoBuildZone> NoBuildZones { get; set; } = new List<SiteNoBuildZone>();
}
