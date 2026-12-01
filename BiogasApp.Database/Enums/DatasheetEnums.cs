namespace BiogasApp.Database.Enums;

/// <summary>Which project system a datasheet's source equipment belongs to.</summary>
public enum DatasheetSourceSystem
{
    Biogas = 1,
    Epc = 2
}

/// <summary>Lifecycle status of a datasheet or one of its revisions.</summary>
public enum DatasheetStatus
{
    Draft = 1,
    InReview = 2,
    Approved = 3,
    Rejected = 4,
    Superseded = 5
}

/// <summary>Section of the datasheet a field is shown under.</summary>
public enum DatasheetFieldGroup
{
    Process = 1,
    Mechanical = 2,
    Utilities = 3,
    Notes = 4
}

/// <summary>Where a field value came from.</summary>
public enum DatasheetValueSource
{
    Calculated = 1,
    Manual = 2,
    Vendor = 3
}

/// <summary>Decision recorded in one approval step.</summary>
public enum DatasheetApprovalDecision
{
    Submitted = 1,
    Approved = 2,
    Rejected = 3
}
