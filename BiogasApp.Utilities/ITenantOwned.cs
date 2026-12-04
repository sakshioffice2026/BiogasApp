namespace BiogasApp.Utilities;

/// <summary>
/// Marks an entity whose rows belong to one tenant (company).
/// The DbContext filters reads by TenantId and stamps it on insert.
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; set; }
}
