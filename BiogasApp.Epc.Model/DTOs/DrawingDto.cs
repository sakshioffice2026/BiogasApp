namespace BiogasApp.Epc.Model.DTOs;

public class DrawingDto
{
    public long Id { get; set; }

    public long ProposalId { get; set; }

    public int DrawingType { get; set; }

    public string DrawingTypeName { get; set; } = string.Empty;

    public string? DrawingNo { get; set; }

    public string? Title { get; set; }

    public int RevisionNo { get; set; }

    public int Status { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string? GeneratedBy { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class DrawingFileDto
{
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public byte[] Content { get; set; } = Array.Empty<byte>();
}
