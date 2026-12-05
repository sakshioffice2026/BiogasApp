using BiogasApp.Database.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;

namespace Web.Authorization;

public sealed class AccessConvention : IControllerModelConvention
{
    private static readonly Dictionary<string, (AppModule Module, string Area)> Biogas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Enquiry"] = (AppModule.Biogas, "Enquiries"),
            ["EnquiryInvite"] = (AppModule.Biogas, "Enquiries"),
            ["EnquiryProposal"] = (AppModule.Biogas, "Proposals"),
            ["Proposal"] = (AppModule.Biogas, "Proposals"),

            ["Project"] = (AppModule.Biogas, "Projects"),
            ["Simulation"] = (AppModule.Biogas, "Projects"),
            ["Feedstock"] = (AppModule.Biogas, "Projects"),
            ["Workflow"] = (AppModule.Biogas, "Projects"),
            ["Dashboard"] = (AppModule.Biogas, "Projects"),
            ["Operations"] = (AppModule.Biogas, "Projects"),

            ["Assessment"] = (AppModule.Biogas, "Design"),
            ["Cad"] = (AppModule.Biogas, "Design"),
            ["Layout"] = (AppModule.Biogas, "Design"),
            ["Pid"] = (AppModule.Biogas, "Design"),
            ["Site"] = (AppModule.Biogas, "Design"),
            ["Hazop"] = (AppModule.Biogas, "Design"),
            ["Reports"] = (AppModule.None, "Reports"),
            ["RuleAdmin"] = (AppModule.Biogas, "Rules"),

            // Shared by both modules: any user with at least the permission.
            ["Datasheets"] = (AppModule.None, "Design"),
            ["Search"] = (AppModule.None, "Projects")
        };

    private static readonly Dictionary<string, (AppModule Module, string Area)> Epc =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Dashboard"] = (AppModule.Epc, "Projects"),
            ["Hub"] = (AppModule.Epc, "Projects"),
            ["Enquiry"] = (AppModule.Epc, "Enquiries"),
            ["Proposal"] = (AppModule.Epc, "Proposals"),
            ["Project"] = (AppModule.Epc, "Projects"),
            ["Hazop"] = (AppModule.Epc, "Design"),
            ["Drawing"] = (AppModule.Epc, "Design"),
            ["Layout"] = (AppModule.Epc, "Design"),
            ["Pid"] = (AppModule.Epc, "Design"),
            ["Site"] = (AppModule.Epc, "Design"),
            ["Unit"] = (AppModule.Epc, "Design"),
            ["Etp"] = (AppModule.Epc, "Design"),
            ["Stp"] = (AppModule.Epc, "Design"),
            ["Zld"] = (AppModule.Epc, "Design")
        };

    private static readonly HashSet<string> Excluded =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Account",
            "Admin",
            "Home",
            "PublicEnquiry"
        };

    public void Apply(ControllerModel controller)
    {
        var name = controller.ControllerName;
        var area = GetArea(controller);
        var isEpc = string.Equals(area, "Epc", StringComparison.OrdinalIgnoreCase);

        if (!isEpc && Excluded.Contains(name))
        {
            return;
        }

        var map = isEpc ? Epc : Biogas;
        if (!map.TryGetValue(name, out var rule))
        {
            return;
        }

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(rule.Module, rule.Area))
            .Build();

        controller.Filters.Add(new AuthorizeFilter(policy));
    }

    private static string? GetArea(ControllerModel controller)
    {
        if (controller.RouteValues.TryGetValue("area", out var value) && !string.IsNullOrEmpty(value))
        {
            return value;
        }

        return controller.Attributes.OfType<AreaAttribute>().FirstOrDefault()?.RouteValue;
    }
}
