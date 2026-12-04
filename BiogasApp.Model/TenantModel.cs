using BiogasApp.Database.Enums;

namespace BiogasApp.Model;

public class TenantModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public AppModule Modules { get; set; } = AppModule.All;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}