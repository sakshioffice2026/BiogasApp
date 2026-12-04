using BiogasApp.Database.Enums;

namespace BiogasApp.Database.Entities;

public class Tenant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public AppModule Modules { get; set; } = AppModule.All;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<VendorRateCard> RateCards { get; set; } = new List<VendorRateCard>();
}