namespace BiogasApp.Utilities;

public static class RolePermissionMap
{
    public const string SuperAdmin = "SuperAdmin";
    public const string ClientAdmin = "ClientAdmin";
    public const string SalesPerson = "SalesPerson";
    public const string Employee = "Employee";

    private static readonly Dictionary<string, HashSet<string>> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [SuperAdmin] = new HashSet<string>(Permissions.All, StringComparer.OrdinalIgnoreCase),

            [ClientAdmin] = new HashSet<string>(
                Permissions.All.Where(p => p != Permissions.AdminTenants && p != Permissions.RulesEdit),
                StringComparer.OrdinalIgnoreCase),

            [SalesPerson] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Permissions.EnquiriesView,
                Permissions.EnquiriesEdit,
                Permissions.ProposalsView,
                Permissions.ProposalsEdit,
                Permissions.PricingView,
                Permissions.ProjectsView,
                Permissions.DesignView,
                Permissions.ReportsView
            },

            [Employee] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Permissions.ProjectsView,
                Permissions.ProjectsEdit,
                Permissions.DesignView,
                Permissions.DesignEdit,
                Permissions.EnquiriesView,
                Permissions.ProposalsView,
                Permissions.ReportsView
            }
        };

    public static bool Has(string? role, string permission) =>
        role != null
        && Map.TryGetValue(role, out var set)
        && set.Contains(permission);

    public static bool HasAny(IEnumerable<string> roles, string permission) =>
        roles.Any(r => Has(r, permission));
}
