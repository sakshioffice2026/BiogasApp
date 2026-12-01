using BiogasApp.Database.Enums;

namespace BiogasApp.Model.DTOs;

/// <summary>
/// The datasheet register for one project. Biogas and EPC adapters both fill this shape.
/// Source ids stay strings: a Guid for Biogas, a long for EPC.
/// </summary>
public class CommonDatasheetWorkspaceDto
{
    public DatasheetSourceSystem SourceSystem { get; set; }
    public string SourceProjectId { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>Plant label for display, for example "Biogas", "ETP", "STP" or "ZLD".</summary>
    public string PlantType { get; set; } = string.Empty;

    public List<CommonDatasheetListItemDto> Items { get; set; } = new();
}

/// <summary>One equipment row in the register. DatasheetId is null until a record is first saved.</summary>
public class CommonDatasheetListItemDto
{
    public Guid? DatasheetId { get; set; }
    public string SourceEquipmentId { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;

    public DatasheetStatus Status { get; set; } = DatasheetStatus.Draft;
    public int CurrentRevisionNo { get; set; }
    public bool HasSavedRecord => DatasheetId.HasValue;
}

/// <summary>The full datasheet shown in the editor: header, fields, vendor data and history.</summary>
public class CommonDatasheetDto
{
    public Guid? DatasheetId { get; set; }
    public DatasheetSourceSystem SourceSystem { get; set; }
    public string SourceProjectId { get; set; } = string.Empty;
    public string SourceEquipmentId { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;

    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;

    public DatasheetStatus Status { get; set; } = DatasheetStatus.Draft;
    public int CurrentRevisionNo { get; set; }

    public List<CommonDatasheetFieldDto> Fields { get; set; } = new();
    public CommonDatasheetVendorDto? Vendor { get; set; }
    public List<CommonDatasheetRevisionDto> Revisions { get; set; } = new();
}

public class CommonDatasheetFieldDto
{
    public DatasheetFieldGroup Group { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public int SortOrder { get; set; }
    public DatasheetValueSource Source { get; set; } = DatasheetValueSource.Calculated;
    public string? BasisRef { get; set; }
}

public class CommonDatasheetVendorDto
{
    public string? VendorName { get; set; }
    public string? QuoteRef { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? Material { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? Price { get; set; }
    public string? Currency { get; set; }
    public int? DeliveryWeeks { get; set; }
    public string? Remarks { get; set; }
}

public class CommonDatasheetRevisionDto
{
    public int RevisionNo { get; set; }
    public DatasheetStatus Status { get; set; }
    public string? Remarks { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<CommonDatasheetApprovalDto> Approvals { get; set; } = new();
}

public class CommonDatasheetApprovalDto
{
    public DatasheetApprovalDecision Decision { get; set; }
    public string? Comments { get; set; }
    public string? DecidedBy { get; set; }
    public DateTime DecidedAt { get; set; }
}

/// <summary>Request to save a datasheet as a new revision.</summary>
public class SaveCommonDatasheetRequest
{
    public DatasheetSourceSystem SourceSystem { get; set; }
    public string SourceProjectId { get; set; } = string.Empty;
    public string SourceEquipmentId { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public List<CommonDatasheetFieldDto> Fields { get; set; } = new();
    public CommonDatasheetVendorDto? Vendor { get; set; }
}

/// <summary>Request to submit, approve or reject the latest revision.</summary>
public class DecideCommonDatasheetRequest
{
    public Guid DatasheetId { get; set; }
    public int RevisionNo { get; set; }
    public DatasheetApprovalDecision Decision { get; set; }
    public string? Comments { get; set; }
}