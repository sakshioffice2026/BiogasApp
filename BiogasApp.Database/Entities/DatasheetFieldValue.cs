using BiogasApp.Database.Enums;

namespace BiogasApp.Database.Entities;

/// <summary>
/// One field of a datasheet revision. Values are stored as text with a unit,
/// so Biogas fields and EPC JSON parameters fit the same shape.
/// </summary>
public class DatasheetFieldValue
{
    public Guid Id { get; set; }
    public Guid DatasheetRevisionId { get; set; }

    public DatasheetFieldGroup Group { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public int SortOrder { get; set; }

    public DatasheetValueSource Source { get; set; } = DatasheetValueSource.Calculated;

    /// <summary>Optional reference to the design criteria or rule behind the value.</summary>
    public string? BasisRef { get; set; }

    public DatasheetRevision? DatasheetRevision { get; set; }
}