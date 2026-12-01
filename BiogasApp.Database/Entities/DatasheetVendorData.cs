namespace BiogasApp.Database.Entities;

/// <summary>
/// Vendor details for one datasheet. It mirrors the legacy PidEquipmentVendorData
/// fields and adds vendor name and quote reference, but is keyed by the common
/// datasheet so it works for both Biogas and EPC equipment.
/// </summary>
public class DatasheetVendorData
{
    public Guid Id { get; set; }
    public Guid DatasheetId { get; set; }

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

    public string? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Datasheet? Datasheet { get; set; }
}