namespace BiogasApp.Utilities;

public static class Permissions
{
    public const string EnquiriesView = "Enquiries.View";
    public const string EnquiriesEdit = "Enquiries.Edit";

    public const string ProposalsView = "Proposals.View";
    public const string ProposalsEdit = "Proposals.Edit";

    public const string ProjectsView = "Projects.View";
    public const string ProjectsEdit = "Projects.Edit";

    public const string DesignView = "Design.View";
    public const string DesignEdit = "Design.Edit";

    public const string PricingView = "Pricing.View";

    public const string RulesEdit = "Rules.Edit";

    public const string ReportsView = "Reports.View";

    public const string AdminUsers = "Admin.Users";
    public const string AdminTenants = "Admin.Tenants";

    public static readonly string[] All =
    {
        EnquiriesView, EnquiriesEdit,
        ProposalsView, ProposalsEdit,
        ProjectsView, ProjectsEdit,
        DesignView, DesignEdit,
        PricingView,
        RulesEdit,
        ReportsView,
        AdminUsers, AdminTenants
    };
}
