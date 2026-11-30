namespace Web.Workspace;

/// <summary>
/// Which project system a project belongs to. The two systems stay separate;
/// this value only tells the shell which adapter and URLs to use.
/// </summary>
public enum ProjectSystem
{
    Biogas = 1,
    Epc = 2
}

/// <summary>
/// Plant type as shown in the workspace. Named differently from the EPC database
/// enum PlantType on purpose, so both can be imported in the same file.
/// </summary>
public enum WorkspacePlantType
{
    Unknown = 0,
    Biogas = 1,
    Etp = 2,
    Stp = 3,
    Zld = 4
}

/// <summary>
/// Common engineering modules shown in the project navigation. A system only
/// shows the modules its adapter reports as available.
/// </summary>
public enum WorkspaceModule
{
    Overview = 0,
    Enquiry = 1,
    Proposal = 2,
    SiteAssessment = 3,
    Pfd = 4,
    SiteLayout = 5,
    Pid = 6,
    EquipmentRegister = 7,
    Datasheets = 8,
    Reports = 9
}

/// <summary>
/// The one project description the shared shell reads. ProjectId is always a
/// string: a Guid for Biogas, a long for EPC. It is never converted between systems.
/// </summary>
public sealed record ProjectContext(
    ProjectSystem System,
    string ProjectId,
    WorkspacePlantType PlantType,
    string Name,
    string? Code = null,
    string? Status = null)
{
    public string Key => $"{System}:{ProjectId}";
}
