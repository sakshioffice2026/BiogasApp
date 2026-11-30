namespace BiogasApp.Epc.Model.DTOs;

public class SiteLayoutSummaryDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public int VersionNo { get; set; }

    public int Origin { get; set; }

    public string OriginName { get; set; } = string.Empty;

    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class SiteLayoutDto : SiteLayoutSummaryDto
{
    public int RuleSetVersion { get; set; }

    public List<SiteLayoutItemDto> Items { get; set; } = new();

    public List<List<SitePointDto>> Roads { get; set; } = new();

    public List<SiteLayoutWarningDto> Warnings { get; set; } = new();

    public string PreviewSvg { get; set; } = string.Empty;
}

public class SiteLayoutItemDto
{
    public long Id { get; set; }

    public long EquipmentItemId { get; set; }

    public string TagNo { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int InstanceNo { get; set; } = 1;

    public decimal X { get; set; }

    public decimal Y { get; set; }

    public decimal RotationDeg { get; set; }

    public decimal WidthM { get; set; }

    public decimal LengthM { get; set; }

    public bool IsCircle { get; set; }

    public bool IsLocked { get; set; }
}

public class SiteLayoutWarningDto
{
    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public long? EquipmentItemId { get; set; }

    public int InstanceNo { get; set; }

    public double? ActualDistanceM { get; set; }

    public double? RequiredDistanceM { get; set; }
}
