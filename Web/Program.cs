using BiogasApp.Business.Engine;
using BiogasApp.Business.Financial;
using BiogasApp.Business.Hazop;
using BiogasApp.Business.Pid;
using BiogasApp.Database;
using BiogasApp.Repositories.Contracts;
using BiogasApp.Repositories.Repositories;
using BiogasApp.Utilities;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Web.Areas.Epc;
using Web.Authorization;
using Web.Services;
using Web.Workspace;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews(options =>
{
    options.Conventions.Add(new AccessConvention());
});
// ---------- Database (MySQL) ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing in appsettings.json.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

// ---------- EPC (ETP, STP, ZLD) ----------
builder.Services.AddEpc(connectionString);

// ---------- Authentication (cookie) ----------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = true;
    });

// ---------- Authorization (module + role permissions) ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddScoped<ITenantContext, TenantContext>();
// ---------- Repositories ----------
builder.Services.AddScoped<IUnitOfWork, UnitOfWorks>();
builder.Services.AddScoped<IAccount, AccountRepository>();
builder.Services.AddScoped<ITenant, TenantRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IFeedstockRepository, FeedstockRepository>();
builder.Services.AddScoped<ISimulationRepository, SimulationRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IRateCardRepository, RateCardRepository>();
builder.Services.AddScoped<IRazorViewRenderer, RazorViewRenderRepository>();
builder.Services.AddScoped<IProposalExport, ProposalExportRepository>();
builder.Services.AddSingleton<SensitivityAnalyzer>();
builder.Services.AddScoped<ExceptionHandlerRepository>();
builder.Services.AddScoped<IEnquiryRepository, EnquiryRepository>();
builder.Services.AddScoped<IEnquiryProposalRepository, EnquiryProposalRepository>();
builder.Services.AddScoped<IEnquiryInviteRepository, EnquiryInviteRepository>();
builder.Services.AddScoped<ISiteRepository, SiteRepository>();
builder.Services.AddScoped<IClearanceRuleRepository, ClearanceRuleRepository>();
builder.Services.AddScoped<ISiteLayoutRepository, SiteLayoutRepository>();
builder.Services.AddScoped<IAssessmentRepository, AssessmentRepository>();
builder.Services.AddScoped<IPidRepository, PidRepository>();
builder.Services.AddScoped<IPidExport, PidExportRepository>();
builder.Services.AddScoped<PidTagService>();
builder.Services.AddScoped<PidTemplateBuilder>();
builder.Services.AddScoped<PidAutoLayoutService>();
builder.Services.AddScoped<IDatasheetExport, DatasheetExportRepository>();
builder.Services.AddScoped<GasTreatmentService>();
builder.Services.AddScoped<GasHolderService>();
builder.Services.AddScoped<PumpPipingService>();
builder.Services.AddScoped<UtilitiesService>();
builder.Services.AddScoped<IFeedScenarioRepository, FeedScenarioRepository>();
// ---------- Common datasheets (Biogas + EPC) ----------
builder.Services.AddScoped<IDatasheetSourceAdapter, BiogasDatasheetSourceAdapter>();
builder.Services.AddScoped<IDatasheetSourceAdapter, BiogasApp.Epc.Business.Services.EpcDatasheetSourceAdapter>();
builder.Services.AddScoped<IDatasheetService, DatasheetService>();
builder.Services.AddScoped<ICommonDatasheetExport, CommonDatasheetExport>();
// ---------- HAZOP ----------
builder.Services.AddScoped<IHazopRepository, HazopRepository>();
builder.Services.AddScoped<IHazopExport, HazopExportRepository>();
builder.Services.AddScoped<HazopNodeBuilder>();
builder.Services.AddScoped<HazopDeviationGenerator>();
builder.Services.AddScoped<SafeguardMatcher>();
builder.Services.AddScoped<GapAnalyzer>();
// ---------- EPC drawings ----------
builder.Services.AddScoped<BiogasApp.Epc.Repositories.Contracts.IDrawingRepository, BiogasApp.Epc.Repositories.Repositories.DrawingRepository>();
builder.Services.AddScoped<BiogasApp.Epc.Business.Contracts.IDrawingService, BiogasApp.Epc.Business.Drawing.DrawingService>();
builder.Services.AddScoped<BiogasApp.Epc.Repositories.Contracts.ISiteAssessmentRepository, BiogasApp.Epc.Repositories.Repositories.SiteAssessmentRepository>();
builder.Services.AddScoped<BiogasApp.Epc.Business.Contracts.ISiteAssessmentService, BiogasApp.Epc.Business.Site.SiteAssessmentService>();
builder.Services.AddScoped<BiogasApp.Epc.Repositories.Contracts.ISiteLayoutRepository, BiogasApp.Epc.Repositories.Repositories.SiteLayoutRepository>();
builder.Services.AddScoped<BiogasApp.Epc.Business.Contracts.ILayoutService, BiogasApp.Epc.Business.Layout.LayoutService>();
builder.Services.AddScoped<BiogasApp.Epc.Repositories.Contracts.IPidRepository, BiogasApp.Epc.Repositories.Repositories.PidRepository>();
builder.Services.AddScoped<BiogasApp.Epc.Business.Contracts.IPidService, BiogasApp.Epc.Business.Pid.PidService>();

// ---------- CAD generation (built-in layout engine) ----------
builder.Services.AddScoped<ICadGeneration, CadGenerationRepository>();
builder.Services.AddHttpClient<IReceptorProvider, OsmReceptorProvider>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(40);
});
// ---------- Artifact storage (local disk) ----------
var artifactRoot = builder.Configuration["ArtifactStorage:RootPath"];
if (string.IsNullOrWhiteSpace(artifactRoot))
{
    artifactRoot = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "artifacts");
}
builder.Services.AddSingleton<IArtifactStorage>(_ => new LocalArtifactStorage(artifactRoot));

// ---------- Calculation engine ----------
builder.Services.AddScoped<FeedstockBlendingService>();
builder.Services.AddScoped<DigesterSizingService>();
builder.Services.AddScoped<GasYieldService>();
builder.Services.AddScoped<HeatBalanceService>();
builder.Services.AddScoped<MechanicalSizingService>();
builder.Services.AddScoped<UpgradingService>();
builder.Services.AddScoped<DigestateBomService>();
builder.Services.AddScoped<PreTreatmentService>();
builder.Services.AddScoped<CbgDispatchService>();
builder.Services.AddScoped<ICalculationEngine, CalculationEngine>();

builder.Services.AddScoped<IProjectContextAdapter, BiogasProjectContextAdapter>();
builder.Services.AddScoped<IProjectContextAdapter, EpcProjectContextAdapter>();
builder.Services.AddScoped<IProjectContextProvider, ProjectContextProvider>();

var app = builder.Build();

// ---------- Seed reference data ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await SeedData.InitializeAsync(db);
}

// ---------- HTTP pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Friendly 404 page for browser requests (other status codes are left alone).
app.UseStatusCodePages(context =>
{
    var http = context.HttpContext;
    var wantsHtml = http.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

    if (http.Response.StatusCode == StatusCodes.Status404NotFound
        && wantsHtml
        && !http.Request.Path.StartsWithSegments("/Home/NotFound"))
    {
        http.Response.Redirect("/Home/NotFound");
    }

    return Task.CompletedTask;
});
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Enquiry}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();