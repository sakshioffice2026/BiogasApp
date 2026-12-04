using System.Security.Claims;
using BiogasApp.Database.Enums;
using BiogasApp.Utilities;
using Microsoft.AspNetCore.Authorization;

namespace Web.Authorization;

/// <summary>Treat this action as an Edit even though it is a GET.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequiresEditAttribute : Attribute
{
}

/// <summary>Treat this action as a View even though it is a POST (exports, searches).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequiresViewAttribute : Attribute
{
}

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(AppModule module, string area)
    {
        Module = module;
        Area = area;
    }

    /// <summary>Module the controller belongs to. AppModule.None means any module.</summary>
    public AppModule Module { get; }

    /// <summary>Enquiries, Proposals, Projects, Design, Reports or Rules.</summary>
    public string Area { get; }
}

public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private const string ModulesClaim = "Modules";

    private readonly IHttpContextAccessor _http;

    public PermissionHandler(IHttpContextAccessor http)
    {
        _http = http;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        if (!HasModule(user, requirement.Module))
        {
            return Task.CompletedTask;
        }

        var permission = ResolvePermission(requirement.Area, IsEdit());
        var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value);

        if (RolePermissionMap.HasAny(roles, permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    private static bool HasModule(ClaimsPrincipal user, AppModule required)
    {
        if (required == AppModule.None)
        {
            return true;
        }

        if (!int.TryParse(user.FindFirstValue(ModulesClaim), out var value))
        {
            return false;
        }

        return ((AppModule)value & required) == required;
    }

    private bool IsEdit()
    {
        var httpContext = _http.HttpContext;
        if (httpContext == null)
        {
            return true;
        }

        var metadata = httpContext.GetEndpoint()?.Metadata;
        if (metadata?.GetMetadata<RequiresEditAttribute>() != null)
        {
            return true;
        }

        if (metadata?.GetMetadata<RequiresViewAttribute>() != null)
        {
            return false;
        }

        var method = httpContext.Request.Method;
        return !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));
    }

    private static string ResolvePermission(string area, bool isEdit) => area switch
    {
        "Enquiries" => isEdit ? Permissions.EnquiriesEdit : Permissions.EnquiriesView,
        "Proposals" => isEdit ? Permissions.ProposalsEdit : Permissions.ProposalsView,
        "Projects" => isEdit ? Permissions.ProjectsEdit : Permissions.ProjectsView,
        "Design" => isEdit ? Permissions.DesignEdit : Permissions.DesignView,
        "Reports" => Permissions.ReportsView,
        "Rules" => Permissions.RulesEdit,
        _ => Permissions.AdminUsers
    };
}
