using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Database.Entities;

public class SiteNoBuildZone : BaseEntity
{
    public long SiteAssessmentId { get; set; }

    public EpcNoBuildReason Reason { get; set; }

    public string PolygonJson { get; set; } = "[]";

    public string? Notes { get; set; }

    public SiteAssessment? SiteAssessment { get; set; }
}
