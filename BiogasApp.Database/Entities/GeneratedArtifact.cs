using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Database.Entities;

public class GeneratedArtifact : ITenantOwned
{
    public Guid Id { get; set; }
    public Guid SimulationRunId { get; set; }
    public Guid TenantId { get; set; }
    public ArtifactType ArtifactType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string Checksum { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public SimulationRun? SimulationRun { get; set; }
}
