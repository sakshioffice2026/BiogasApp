using BiogasApp.Epc.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class DrawingRecord : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }

    public long ProjectId { get; set; }

    public DrawingType DrawingType { get; set; }

    public string? DrawingNo { get; set; }

    public string? Title { get; set; }

    public int RevisionNo { get; set; } = 1;

    public byte Status { get; set; } = 1;

    public string? GeneratedBy { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public Project Project { get; set; } = null!;
}
