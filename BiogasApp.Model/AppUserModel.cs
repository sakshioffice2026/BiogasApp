using BiogasApp.Database.Enums;

namespace BiogasApp.Model;

public class AppUserModel
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public AppModule Modules { get; set; } = AppModule.All;
    public DateTime CreatedAt { get; set; }
}