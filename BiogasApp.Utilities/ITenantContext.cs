namespace BiogasApp.Utilities;

/// <summary>
/// Supplies the tenant of the current request (or of background work) to the data layer.
/// </summary>
public interface ITenantContext
{
    /// <summary>
    /// Tenant of the signed-in user, or of the explicit scope started with <see cref="UseTenant"/>.
    /// Null when nobody is signed in and no scope is active.
    /// </summary>
    Guid? TenantId { get; }

    /// <summary>True when the signed-in user is a SuperAdmin.</summary>
    bool IsSuperAdmin { get; }

    /// <summary>
    /// True when query filters must not restrict rows by tenant.
    /// Only a SuperAdmin in "all tenants" mode gets this; it is false for everyone else.
    /// </summary>
    bool ViewAllTenants { get; }

    /// <summary>
    /// Runs work for one explicit tenant (background jobs, seeding). Dispose the result to leave the scope.
    /// </summary>
    IDisposable UseTenant(Guid tenantId);
}
