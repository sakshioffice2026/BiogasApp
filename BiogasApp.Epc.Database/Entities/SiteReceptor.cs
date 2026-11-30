using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Database.Entities;

public class SiteReceptor : BaseEntity
{
    public long SiteAssessmentId { get; set; }

    public EpcReceptorType ReceptorType { get; set; }

    public string? Name { get; set; }

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public decimal DistanceFromPlotM { get; set; }

    public EpcReceptorSource Source { get; set; }

    public bool IsConfirmed { get; set; }

    public SiteAssessment? SiteAssessment { get; set; }
}
