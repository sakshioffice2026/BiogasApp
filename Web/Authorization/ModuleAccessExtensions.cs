using System.Security.Claims;
using BiogasApp.Database.Enums;
using BiogasApp.Utilities;

namespace Web.Authorization;

/// <summary>
/// One place to ask "does the signed-in user have this module?".
/// Reads the "Modules" claim (an int holding AppModule flags).
/// SuperAdmin always has every module, matching _Layout.cshtml.
/// </summary>
public static class ModuleAccessExtensions
{
    private const string ModulesClaim = "Modules";

    /// <summary>Returns the AppModule flags the user holds.</summary>
    public static AppModule GetModules(this ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return AppModule.None;
        }

        if (user.IsInRole(RolePermissionMap.SuperAdmin))
        {
            return AppModule.All;
        }

        return int.TryParse(user.FindFirstValue(ModulesClaim), out var value)
            ? (AppModule)value
            : AppModule.None;
    }

    /// <summary>True when the user holds the given module. AppModule.None always returns true.</summary>
    public static bool HasModule(this ClaimsPrincipal user, AppModule module)
    {
        if (module == AppModule.None)
        {
            return true;
        }

        return (user.GetModules() & module) == module;
    }
}
