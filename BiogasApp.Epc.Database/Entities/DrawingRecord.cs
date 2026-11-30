
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Database.Entities;

public class DrawingRecord : BaseEntity
{
    public long ProposalId { get; set; }

    public DrawingType DrawingType { get; set; }

    public string? DrawingNo { get; set; }

    public string? Title { get; set; }

    public int RevisionNo { get; set; } = 1;

    public byte Status { get; set; } = 1;

    public string? GeneratedBy { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public Proposal Proposal { get; set; } = null!;
}