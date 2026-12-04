using BiogasApp.Business.Engine;
using BiogasApp.Business.Financial;
using BiogasApp.Business.Rules;
using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Model.ViewModel;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Web.Authorization;

namespace Web.Controllers;

public class SimulationController : Controller
{
    private const decimal DigesterUnitCost = 185000m;
    private const decimal UpgradingSkidUnitCost = 320000m;
    private const decimal HeatExchangerUnitCost = 450000m;
    private const decimal CompressorUnitCost = 4500000m;
    private const decimal CascadeBankUnitCost = 600000m;
    private const decimal ShredderUnitCost = 1200000m;
    private const decimal SlurryMixTankUnitCost = 800000m;
    private const decimal DigestateSeparatorUnitCost = 1500000m;
    private const decimal CbgDispatchUnitCost = 2500000m;
    private const decimal RccRatePerM3 = 8000m;
    private const decimal ExcavationRatePerM3 = 300m;
    private const decimal SteelRatePerTon = 65000m;

    // Starting CBG price (INR/kg) on the Risk page; the user can change it there.
    private const double DefaultCbgPricePerKg = 55.0;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IProjectRepository _projects;
    private readonly IFeedstockRepository _feedstocks;
    private readonly ISimulationRepository _simulations;
    private readonly IFeedScenarioRepository _scenarios;
    private readonly IDashboardRepository _dashboards;
    private readonly ICalculationEngine _engine;
    private readonly UpgradingService _upgrading;
    private readonly IProposalExport _proposals;
    private readonly SensitivityAnalyzer _sensitivity;
    private readonly ILogger<SimulationController> _logger;

    public SimulationController(
        IProjectRepository projects,
        IFeedstockRepository feedstocks,
        ISimulationRepository simulations,
        IFeedScenarioRepository scenarios,
        IDashboardRepository dashboards,
        ICalculationEngine engine,
        UpgradingService upgrading,
        IProposalExport proposals,
        SensitivityAnalyzer sensitivity,
        ILogger<SimulationController> logger)
    {
        _projects = projects;
        _feedstocks = feedstocks;
        _simulations = simulations;
        _scenarios = scenarios;
        _dashboards = dashboards;
        _engine = engine;
        _upgrading = upgrading;
        _proposals = proposals;
        _sensitivity = sensitivity;
        _logger = logger;
    }

    // ------------------------------------------------------------------ Mixer

    [HttpGet]
    public async Task<IActionResult> Mixer(Guid projectId, Guid? scenarioId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        FeedScenario? scenario = null;
        if (scenarioId.HasValue)
        {
            scenario = await _scenarios.GetAsync(scenarioId.Value, cancellationToken);
            if (scenario == null || scenario.ProjectId != projectId)
            {
                return NotFound();
            }
        }

        var all = await _feedstocks.GetAllAsync(null, null, cancellationToken);
        var names = all.ToDictionary(f => f.Id, f => f.Name);

        var model = new MixerViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            AvailableFeedstocks = all.Select(ToFeedstockViewModel).ToList()
        };

        if (scenario != null)
        {
            model.FeedScenarioId = scenario.Id;
            model.FeedScenarioName = scenario.Name;
            model.StartMonth = scenario.StartMonth;
            model.EndMonth = scenario.EndMonth;
            model.OperatingDays = scenario.OperatingDays;
            model.TargetSlurryTsPercent = (double)scenario.TargetSlurryTsPercent;
            model.Rows = scenario.Items.Select(i => new MixerRowViewModel
            {
                FeedstockId = i.FeedstockId,
                FeedstockName = names.TryGetValue(i.FeedstockId, out var sn) ? sn : string.Empty,
                DailyTonnageTpd = i.DailyTonnageTpd,
                CustomTsOverride = i.CustomTsOverride,
                CustomVsOverride = i.CustomVsOverride
            }).ToList();
        }
        else
        {
            var mix = await _projects.GetFeedstockMixAsync(projectId, cancellationToken);
            model.Rows = mix.Select(m => new MixerRowViewModel
            {
                FeedstockId = m.FeedstockId,
                FeedstockName = names.TryGetValue(m.FeedstockId, out var n) ? n : string.Empty,
                DailyTonnageTpd = m.DailyTonnageTpd,
                SeasonalAvailabilityDays = m.SeasonalAvailabilityDays,
                CustomTsOverride = m.CustomTsOverride,
                CustomVsOverride = m.CustomVsOverride
            }).ToList();
        }

        await FillScenarioPickerAsync(project.Id, cancellationToken);
        await FillGaugesAsync(model, project, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [RequiresView]
    public async Task<IActionResult> Preview([FromBody] MixerViewModel model, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(model.ProjectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        await FillGaugesAsync(model, project, cancellationToken);

        return Json(new
        {
            totalFeedTpd = model.TotalFeedTpd,
            blendedTsPercent = model.BlendedTsPercent,
            blendedCnRatio = model.BlendedCnRatio,
            cnGaugeZone = model.CnGaugeZone,
            warnings = model.Warnings
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Run(MixerViewModel model, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(model.ProjectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        model.Rows = (model.Rows ?? new List<MixerRowViewModel>())
            .Where(r => r.FeedstockId != Guid.Empty && r.DailyTonnageTpd > 0)
            .ToList();

        if (!ModelState.IsValid || model.Rows.Count == 0)
        {
            if (model.Rows.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Add at least one feedstock with a tonnage above zero.");
            }

            model.ProjectName = project.Name;
            var all = await _feedstocks.GetAllAsync(null, null, cancellationToken);
            model.AvailableFeedstocks = all.Select(ToFeedstockViewModel).ToList();
            await FillScenarioPickerAsync(project.Id, cancellationToken);
            await FillGaugesAsync(model, project, cancellationToken);
            return View(nameof(Mixer), model);
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(model.FeedScenarioName))
            {
                var scenarioRun = await SaveAndRunScenarioAsync(project, model, cancellationToken);
                TempData["Success"] = $"Simulation v{scenarioRun.RunVersion} completed for scenario \"{model.FeedScenarioName.Trim()}\".";
                return RedirectToAction(nameof(Dashboard), new { runId = scenarioRun.Id });
            }

            var mix = model.Rows.Select(r => new ProjectFeedstockMix
            {
                Id = Guid.NewGuid(),
                ProjectId = project.Id,
                FeedstockId = r.FeedstockId,
                DailyTonnageTpd = r.DailyTonnageTpd,
                SeasonalAvailabilityDays = r.SeasonalAvailabilityDays <= 0 ? 365 : r.SeasonalAvailabilityDays,
                CustomTsOverride = r.CustomTsOverride,
                CustomVsOverride = r.CustomVsOverride
            }).ToList();

            await _projects.SaveFeedstockMixAsync(project.Id, mix, cancellationToken);

            var inputs = await BuildInputsAsync(mix, cancellationToken);
            var result = _engine.Run(new CalculationInput(
                inputs,
                project.DigesterRegime,
                project.UpgradingTech,
                (double)project.AmbientTempMinC,
                model.TargetSlurryTsPercent));

            var version = await _simulations.GetNextRunVersionAsync(project.Id, cancellationToken);
            var run = BuildRun(project, version, result);
            var equipment = BuildEquipment(run.Id, project.UpgradingTech, result);

            await _simulations.AddRunAsync(run, equipment, cancellationToken);

            if (project.Status == ProjectStatus.Draft)
            {
                await _projects.SetStatusAsync(project.Id, ProjectStatus.Simulated, cancellationToken);
            }

            TempData["Success"] = $"Simulation v{version} completed.";
            return RedirectToAction(nameof(Dashboard), new { runId = run.Id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Simulation failed for project {ProjectId}", project.Id);
            ModelState.AddModelError(string.Empty, "Simulation failed. Check the inputs and try again.");
        }

        model.ProjectName = project.Name;
        var feedstocks = await _feedstocks.GetAllAsync(null, null, cancellationToken);
        model.AvailableFeedstocks = feedstocks.Select(ToFeedstockViewModel).ToList();
        await FillScenarioPickerAsync(project.Id, cancellationToken);
        return View(nameof(Mixer), model);
    }

    // ------------------------------------------------------------------ Scenarios

    [HttpGet]
    public async Task<IActionResult> Scenarios(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        var scenarios = await _scenarios.GetByProjectAsync(projectId, cancellationToken);
        var latest = await _scenarios.GetLatestRunsByScenarioAsync(projectId, cancellationToken);

        var model = new ScenarioComparisonViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            OlrDesignLimitKgVsM3Day = GetOlrLimit(project.DigesterRegime)
        };

        foreach (var s in scenarios)
        {
            var row = new ScenarioRowViewModel { Scenario = ToScenarioDto(s) };
            if (latest.TryGetValue(s.Id, out var run))
            {
                row.HasRun = true;
                row.RunId = run.Id;
                row.RunVersion = run.RunVersion;
                row.TotalFeedTpd = run.TotalFeedTpd;
                row.BlendedVsTpd = run.BlendedVsTpd;
                row.RawBiogasNm3Day = run.RawBiogasNm3Day;
                row.NetCbgKgDay = run.NetCbgKgDay;
            }

            model.Scenarios.Add(row);
        }

        var design = scenarios.FirstOrDefault(x => x.IsDesignCase);
        if (design != null && latest.TryGetValue(design.Id, out var designRun))
        {
            model.DesignWorkingVolumeM3 = await GetDigesterWorkingVolumeAsync(designRun.Id, cancellationToken);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunScenario(Guid scenarioId, CancellationToken cancellationToken)
    {
        var scenario = await _scenarios.GetAsync(scenarioId, cancellationToken);
        if (scenario == null)
        {
            return NotFound();
        }

        var project = await _projects.GetByIdAsync(scenario.ProjectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        try
        {
            var run = await RunScenarioAsync(project, scenario, cancellationToken);
            TempData["Success"] = $"Simulation v{run.RunVersion} completed for scenario \"{scenario.Name}\".";
            return RedirectToAction(nameof(Dashboard), new { runId = run.Id });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            TempData["Error"] = $"{scenario.Name}: {ex.Message}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scenario {ScenarioId} simulation failed", scenarioId);
            TempData["Error"] = $"{scenario.Name}: simulation failed. Check the feed mix and try again.";
        }

        return RedirectToAction(nameof(Scenarios), new { projectId = project.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunAllScenarios(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        var scenarios = await _scenarios.GetByProjectAsync(projectId, cancellationToken);
        if (scenarios.Count == 0)
        {
            TempData["Error"] = "Add at least one scenario first.";
            return RedirectToAction(nameof(Scenarios), new { projectId });
        }

        var completed = 0;
        var failed = new List<string>();

        foreach (var scenario in scenarios)
        {
            try
            {
                await RunScenarioAsync(project, scenario, cancellationToken);
                completed++;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                failed.Add($"{scenario.Name}: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scenario {ScenarioId} simulation failed", scenario.Id);
                failed.Add($"{scenario.Name}: simulation failed.");
            }
        }

        if (completed > 0)
        {
            TempData["Success"] = $"{completed} scenario run(s) completed.";
        }

        if (failed.Count > 0)
        {
            TempData["Error"] = string.Join(" | ", failed);
        }

        return RedirectToAction(nameof(Scenarios), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDesignScenario(Guid scenarioId, CancellationToken cancellationToken)
    {
        var scenario = await _scenarios.GetAsync(scenarioId, cancellationToken);
        if (scenario == null)
        {
            return NotFound();
        }

        await _scenarios.SetDesignCaseAsync(scenario.ProjectId, scenario.Id, cancellationToken);
        TempData["Success"] = $"\"{scenario.Name}\" is now the design case.";
        return RedirectToAction(nameof(Scenarios), new { projectId = scenario.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteScenario(Guid scenarioId, CancellationToken cancellationToken)
    {
        var scenario = await _scenarios.GetAsync(scenarioId, cancellationToken);
        if (scenario == null)
        {
            return NotFound();
        }

        await _scenarios.DeleteAsync(scenarioId, cancellationToken);
        TempData["Success"] = $"Scenario \"{scenario.Name}\" deleted.";
        return RedirectToAction(nameof(Scenarios), new { projectId = scenario.ProjectId });
    }

    // ------------------------------------------------------------------ Results

    [HttpGet]
    public async Task<IActionResult> Dashboard(Guid runId, UpgradingTech? tech, CancellationToken cancellationToken)
    {
        var run = await _simulations.GetRunAsync(runId, cancellationToken);
        if (run == null)
        {
            return NotFound();
        }

        var project = await _projects.GetByIdAsync(run.ProjectId, cancellationToken);
        var result = await _simulations.GetResultDtoAsync(runId, cancellationToken);
        var kpis = await _dashboards.GetDashboardAsync(runId, cancellationToken);
        if (project == null || result == null || kpis == null)
        {
            return NotFound();
        }

        kpis.TechnologyComparison = BuildTechnologyComparison(run);

        var model = new SimulationDashboardViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            SimulationRunId = run.Id,
            RunVersion = run.RunVersion,
            ProjectStatus = project.Status,
            SelectedTechnology = tech ?? project.UpgradingTech,
            Kpis = kpis,
            MassBalance = result.MassBalance,
            DigesterKinetics = result.DigesterKinetics,
            PreTreatment = result.PreTreatment,
            Thermal = result.Thermal,
            Upgrading = result.Upgrading,
            Digestate = result.Digestate,
            Dispatch = result.Dispatch,
            Equipment = result.EquipmentSizing,
            Warnings = result.Warnings
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Results(Guid runId, CancellationToken cancellationToken)
    {
        var result = await _simulations.GetResultDtoAsync(runId, cancellationToken);
        if (result == null)
        {
            return NotFound();
        }

        return View(result);
    }

    // ------------------------------------------------------------------ Risk analysis

    [HttpGet]
    public async Task<IActionResult> Risk(Guid projectId, Guid? runId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        var run = runId.HasValue
            ? await _simulations.GetRunAsync(runId.Value, cancellationToken)
            : await _simulations.GetLatestRunAsync(projectId, cancellationToken);

        if (runId.HasValue && (run == null || run.ProjectId != projectId))
        {
            return NotFound();
        }

        var model = new RiskViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            RunId = run?.Id,
            HasRun = run != null,
            FinancialInputs = new FinancialInputsDto { CbgSellingPricePerKg = DefaultCbgPricePerKg }
        };

        if (run != null)
        {
            try
            {
                model.Baseline = await _proposals.GetFinancialBaselineAsync(
                    run.Id, model.FinancialInputs, null, cancellationToken);
            }
            catch (KeyNotFoundException)
            {
                model.HasRun = false;
            }
        }

        ViewData["ProjectId"] = project.Id;
        ViewData["ProjectName"] = project.Name;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequiresView]
    public async Task<IActionResult> RunSensitivity(
    [FromBody] SensitivityRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.Ranges == null || request.Ranges.Count == 0 || request.Ranges.Count > 10)
        {
            return BadRequest(new { error = "Provide between 1 and 10 ranges." });
        }

        if (request.Ranges.Any(r => r.LowPercent <= -100 || r.HighPercent <= -100 ||
                                    r.LowPercent > 1000 || r.HighPercent > 1000))
        {
            return BadRequest(new { error = "Range percentages must be between -100 and 1000." });
        }

        var run = request.RunId.HasValue
            ? await _simulations.GetRunAsync(request.RunId.Value, cancellationToken)
            : await _simulations.GetLatestRunAsync(request.ProjectId, cancellationToken);

        if (run == null || run.ProjectId != request.ProjectId)
        {
            return NotFound();
        }

        try
        {
            var baseline = await _proposals.GetFinancialBaselineAsync(
                run.Id, request.FinancialInputs ?? new FinancialInputsDto(), null, cancellationToken);

            return Json(_sensitivity.Analyze(baseline, request.Ranges));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet]
    public async Task<IActionResult> History(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project == null)
        {
            return NotFound();
        }

        var runs = await _simulations.GetRunsByProjectAsync(projectId, cancellationToken);

        ViewData["ProjectId"] = project.Id;
        ViewData["ProjectName"] = project.Name;
        return View(runs.OrderByDescending(r => r.RunVersion).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Compare(Guid runA, Guid runB, List<Guid>? runIds, CancellationToken cancellationToken)
    {
        var ids = runIds is { Count: >= 2 }
            ? runIds.Distinct().ToList()
            : new List<Guid> { runA, runB };

        var results = new List<SimulationResultDto>();
        foreach (var id in ids)
        {
            var dto = await _simulations.GetResultDtoAsync(id, cancellationToken);
            if (dto == null)
            {
                return NotFound();
            }

            results.Add(dto);
        }

        return View(results);
    }

    // ------------------------------------------------------------------ Helpers

    private async Task FillScenarioPickerAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var scenarios = await _scenarios.GetByProjectAsync(projectId, cancellationToken);
        ViewData["Scenarios"] = scenarios.Select(ToScenarioDto).ToList();
    }

    private async Task<SimulationRun> SaveAndRunScenarioAsync(
        Project project,
        MixerViewModel model,
        CancellationToken cancellationToken)
    {
        var name = model.FeedScenarioName!.Trim();
        if (await _scenarios.NameExistsAsync(project.Id, name, model.FeedScenarioId, cancellationToken))
        {
            throw new InvalidOperationException($"A scenario named \"{name}\" already exists in this project.");
        }

        var entity = new FeedScenario
        {
            Id = model.FeedScenarioId ?? Guid.Empty,
            ProjectId = project.Id,
            Name = name,
            StartMonth = model.StartMonth is >= 1 and <= 12 ? model.StartMonth : 1,
            EndMonth = model.EndMonth is >= 1 and <= 12 ? model.EndMonth : 12,
            OperatingDays = model.OperatingDays is >= 1 and <= 365 ? model.OperatingDays : 365,
            TargetSlurryTsPercent = (decimal)model.TargetSlurryTsPercent,
            Items = model.Rows.Select(r => new FeedScenarioItem
            {
                FeedstockId = r.FeedstockId,
                DailyTonnageTpd = r.DailyTonnageTpd,
                CustomTsOverride = r.CustomTsOverride,
                CustomVsOverride = r.CustomVsOverride
            }).ToList()
        };

        if (model.FeedScenarioId.HasValue)
        {
            var existing = await _scenarios.GetAsync(model.FeedScenarioId.Value, cancellationToken);
            if (existing == null || existing.ProjectId != project.Id)
            {
                throw new InvalidOperationException("Scenario not found.");
            }

            entity.Description = existing.Description;
            await _scenarios.UpdateAsync(entity, cancellationToken);
        }
        else
        {
            entity = await _scenarios.AddAsync(entity, cancellationToken);
        }

        var saved = await _scenarios.GetAsync(entity.Id, cancellationToken)
            ?? throw new InvalidOperationException("Scenario not found.");

        return await RunScenarioAsync(project, saved, cancellationToken);
    }

    private async Task<SimulationRun> RunScenarioAsync(
        Project project,
        FeedScenario scenario,
        CancellationToken cancellationToken)
    {
        var items = scenario.Items.Where(i => i.DailyTonnageTpd > 0).ToList();
        if (items.Count == 0)
        {
            throw new InvalidOperationException("The scenario has no feedstock with a tonnage above zero.");
        }

        var feedstocks = await _feedstocks.GetByIdsAsync(items.Select(i => i.FeedstockId), cancellationToken);
        var inputs = SimulationRunBuilder.BuildInputs(
            new FeedScenario { ProjectId = scenario.ProjectId, Items = items },
            feedstocks);

        var result = _engine.Run(new CalculationInput(
            inputs,
            project.DigesterRegime,
            project.UpgradingTech,
            (double)project.AmbientTempMinC,
            (double)scenario.TargetSlurryTsPercent));

        var version = await _simulations.GetNextRunVersionAsync(project.Id, cancellationToken);
        var run = SimulationRunBuilder.BuildRun(project.Id, version, result, scenario.Id);
        var equipment = SimulationRunBuilder.BuildEquipment(run.Id, project.UpgradingTech, result);

        await _simulations.AddRunAsync(run, equipment, cancellationToken);

        if (project.Status == ProjectStatus.Draft)
        {
            await _projects.SetStatusAsync(project.Id, ProjectStatus.Simulated, cancellationToken);
        }

        return run;
    }

    private async Task<decimal?> GetDigesterWorkingVolumeAsync(Guid runId, CancellationToken cancellationToken)
    {
        var dto = await _simulations.GetResultDtoAsync(runId, cancellationToken);
        var digester = dto?.EquipmentSizing.FirstOrDefault(
            e => e.EquipmentType == BiogasApp.Repositories.Repositories.DashboardRepository.DigesterEquipmentType);
        if (digester == null)
        {
            return null;
        }

        var perTank = BiogasApp.Repositories.Repositories.DashboardRepository.ReadNumber(digester.ProcessDuty, "workingVolumeM3");
        if (perTank is null or <= 0)
        {
            return null;
        }

        return (decimal)perTank.Value * Math.Max(digester.Quantity, 1);
    }

    private static decimal GetOlrLimit(DigesterRegime regime) => regime == DigesterRegime.Thermophilic
        ? (decimal)BiogasApp.Business.Constants.EngineeringConstants.OlrThermophilicKgVsM3Day
        : (decimal)BiogasApp.Business.Constants.EngineeringConstants.OlrMesophilicKgVsM3Day;

    private static FeedScenarioDto ToScenarioDto(FeedScenario s) => new()
    {
        Id = s.Id,
        ProjectId = s.ProjectId,
        Name = s.Name,
        Description = s.Description,
        StartMonth = s.StartMonth,
        EndMonth = s.EndMonth,
        OperatingDays = s.OperatingDays,
        TargetSlurryTsPercent = s.TargetSlurryTsPercent,
        IsDesignCase = s.IsDesignCase,
        SortOrder = s.SortOrder,
        Items = s.Items.Select(i => new FeedScenarioItemDto
        {
            FeedstockId = i.FeedstockId,
            FeedstockName = i.Feedstock?.Name ?? string.Empty,
            DailyTonnageTpd = i.DailyTonnageTpd,
            CustomTsOverride = i.CustomTsOverride,
            CustomVsOverride = i.CustomVsOverride
        }).ToList()
    };

    private async Task FillGaugesAsync(MixerViewModel model, Project project, CancellationToken cancellationToken)
    {
        model.TotalFeedTpd = 0;
        model.BlendedTsPercent = 0;
        model.BlendedCnRatio = 0;
        model.CnGaugeZone = "Green";
        model.Warnings = new List<string>();

        var rows = (model.Rows ?? new List<MixerRowViewModel>())
            .Where(r => r.FeedstockId != Guid.Empty && r.DailyTonnageTpd > 0)
            .ToList();
        if (rows.Count == 0)
        {
            return;
        }

        try
        {
            var mix = rows.Select(r => new ProjectFeedstockMix
            {
                FeedstockId = r.FeedstockId,
                DailyTonnageTpd = r.DailyTonnageTpd,
                SeasonalAvailabilityDays = r.SeasonalAvailabilityDays,
                CustomTsOverride = r.CustomTsOverride,
                CustomVsOverride = r.CustomVsOverride
            }).ToList();

            var inputs = await BuildInputsAsync(mix, cancellationToken);
            var result = _engine.Run(new CalculationInput(
                inputs,
                project.DigesterRegime,
                project.UpgradingTech,
                (double)project.AmbientTempMinC,
                model.TargetSlurryTsPercent));

            model.TotalFeedTpd = result.Blending.MFeedTotalTpd;
            model.BlendedTsPercent = result.Blending.BlendedTsPct;
            model.BlendedCnRatio = result.Blending.BlendedCnRatio;
            model.CnGaugeZone = FeedstockWarningRules.GetCnGaugeZone(result.Blending.BlendedCnRatio);
            model.Warnings = result.Warnings.ToList();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            model.Warnings = new List<string> { ex.Message };
        }
    }

    private async Task<List<FeedstockInput>> BuildInputsAsync(
        IReadOnlyCollection<ProjectFeedstockMix> mix,
        CancellationToken cancellationToken)
    {
        var feedstocks = await _feedstocks.GetByIdsAsync(mix.Select(m => m.FeedstockId), cancellationToken);
        var lookup = feedstocks.ToDictionary(f => f.Id);

        var inputs = new List<FeedstockInput>();
        foreach (var m in mix)
        {
            if (!lookup.TryGetValue(m.FeedstockId, out var f))
            {
                throw new InvalidOperationException($"Feedstock {m.FeedstockId} was not found.");
            }

            inputs.Add(new FeedstockInput(
                Name: f.Name,
                Category: f.Category.ToString(),
                MFeedTpd: (double)m.DailyTonnageTpd,
                TsPct: (double)(m.CustomTsOverride ?? f.TsPercent),
                VsPctTs: (double)(m.CustomVsOverride ?? f.VsPercentOfTs),
                CnRatio: (double)f.CnRatio,
                Bmp: (double)f.BmpNm3PerKgVs,
                DegradationFactor: (double)f.DegradationFactor));
        }

        return inputs;
    }

    private static SimulationRun BuildRun(Project project, int version, CalculationResult r) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = project.Id,
        RunVersion = version,
        TotalFeedTpd = (decimal)r.Blending.MFeedTotalTpd,
        BlendedTsPercent = (decimal)r.Blending.BlendedTsPct,
        BlendedVsTpd = (decimal)(r.Blending.VsTotalKgDay / 1000.0),
        BlendedCnRatio = (decimal)r.Blending.BlendedCnRatio,
        HrtDays = (decimal)r.Digester.ActualHrtDays,
        OlrKgVsM3Day = (decimal)r.Digester.ActualOlr,
        RawBiogasNm3Day = (decimal)r.Gas.QBiogasNm3Day,
        Ch4Percent = (decimal)r.Gas.Ch4Pct,
        Co2Percent = (decimal)r.Gas.Co2Pct,
        H2sPpm = (decimal)r.Gas.H2sPpm,
        NetCbgKgDay = (decimal)r.Upgrading.MCbgKgDay,
        ParasiticHeatKw = (decimal)r.ParasiticHeatKw,
        ParasiticPowerKw = (decimal)r.ParasiticPowerKw,
        WarningsJson = JsonSerializer.Serialize(r.Warnings, JsonOptions),
        CreatedAt = DateTime.UtcNow
    };

    private static List<SizedEquipment> BuildEquipment(Guid runId, UpgradingTech tech, CalculationResult r)
    {
        var list = new List<SizedEquipment>();

        var digesterGeometry = new Dictionary<string, object?>
        {
            ["diameterM"] = r.Digester.DiameterM,
            ["liquidHeightM"] = r.Digester.LiquidHeightM,
            ["totalHeightM"] = r.Digester.TotalHeightM,
            ["shellThicknessMmArray"] = r.Mechanical.ShellCourses.Select(c => c.SpecifiedMm).ToArray(),
            ["shellCalculatedMmArray"] = r.Mechanical.ShellCourses.Select(c => c.CalculatedMm).ToArray(),
            ["domeHeightM"] = Math.Round(r.Digester.DiameterM * 0.15, 1)
        };
        var digesterDuty = new Dictionary<string, object?>
        {
            ["workingVolumeM3"] = Math.Round(r.Digester.VWorkingPerTankM3, 1),
            ["mixingPowerKw"] = r.Mechanical.TotalMixingPowerKw,
            ["agitatorCount"] = r.Mechanical.AgitatorCount,
            ["powerPerAgitatorKw"] = r.Mechanical.PowerPerAgitatorKw,
            ["heatingThermalKw"] = r.Heat.QTotalThermalDutyKw
        };
        list.Add(Equipment(runId, "D-101", "PRIMARY_DIGESTER_CSTR", r.Digester.NumTanks,
            digesterGeometry, digesterDuty, DigesterUnitCost));

        list.Add(Equipment(runId, "HX-101", "HEAT_EXCHANGER", r.Digester.NumTanks,
            new Dictionary<string, object?> { ["areaM2"] = r.Heat.HeatExchangerAreaM2 },
            new Dictionary<string, object?>
            {
                ["thermalDutyKw"] = r.Heat.QTotalThermalDutyKw,
                ["feedHeatingKw"] = r.Heat.QFeedHeatingKw,
                ["transmissionLossKw"] = r.Heat.QTransmissionLossKw
            },
            HeatExchangerUnitCost));


        list.Add(Equipment(runId, "UPG-101", $"{tech.ToString().ToUpperInvariant()}_UPGRADING_SKID", 1,
            new Dictionary<string, object?>
            {
                ["skidLengthM"] = 12.0,
                ["skidWidthM"] = 3.5,
                ["skidHeightM"] = 3.0
            },
            new Dictionary<string, object?>
            {
                ["rawBiogasInletNm3Hr"] = Math.Round(r.Gas.QBiogasNm3Hr, 1),
                ["upgradingPowerKw"] = r.Upgrading.UpgradingPowerKw,
                ["cbgNm3Day"] = r.Upgrading.QCbgNm3Day,
                ["cbgKgDay"] = r.Upgrading.MCbgKgDay
            },
            UpgradingSkidUnitCost));

        list.Add(Equipment(runId, "CMP-101", "HIGH_PRESSURE_COMPRESSOR", 1,
            new Dictionary<string, object?>(),
            new Dictionary<string, object?>
            {
                ["compressorPowerKw"] = r.Upgrading.CompressorPowerKw,
                ["capacityNm3Hr"] = r.Upgrading.CompressorCapacityNm3Hr
            },
            CompressorUnitCost));

        list.Add(Equipment(runId, "CSC-101", "CASCADE_STORAGE_BANK", Math.Max(r.Upgrading.NumCascadeBanks3000L, 1),
            new Dictionary<string, object?> { ["waterCapacityLitersPerBank"] = 3000 },
                       new Dictionary<string, object?> { ["totalWaterCapacityLiters"] = r.Upgrading.CascadeWaterCapacityLiters },
            CascadeBankUnitCost));

        // Stage 2 pre-treatment
        list.Add(Equipment(runId, "PRE-101", "SHREDDER", 1,
            new Dictionary<string, object?>(),
            new Dictionary<string, object?>
            {
                ["capacityTph"] = r.PreTreatment.ShredderCapacityTph,
                ["powerKw"] = r.PreTreatment.ShredderPowerKw
            },
            ShredderUnitCost));

        list.Add(Equipment(runId, "MIX-101", "SLURRY_MIX_TANK", 1,
            new Dictionary<string, object?>
            {
                ["volumeM3"] = r.PreTreatment.MixTankVolumeM3,
                ["diameterM"] = r.PreTreatment.MixTankDiameterM,
                ["totalHeightM"] = r.PreTreatment.MixTankHeightM
            },
            new Dictionary<string, object?>
            {
                ["mixerPowerKw"] = r.PreTreatment.MixerPowerKw,
                ["dilutionWaterM3Day"] = r.PreTreatment.DilutionWaterM3Day,
                ["dilutionWaterTpd"] = r.Blending.MWaterTpd,
                ["slurryFlowM3Day"] = r.Blending.QSlurryM3Day
            },
            SlurryMixTankUnitCost));


        list.Add(Equipment(runId, "FT-101", "FEED_TANK", 1,
            new Dictionary<string, object?>
            {
                ["volumeM3"] = r.PreTreatment.FeedTankVolumeM3,
                ["diameterM"] = r.PreTreatment.FeedTankDiameterM,
                ["totalHeightM"] = r.PreTreatment.FeedTankHeightM
            },
            new Dictionary<string, object?>
            {
                ["mixerPowerKw"] = r.PreTreatment.FeedTankMixerPowerKw
            },
            0m));

        list.Add(Equipment(runId, "DT-101", "DIGESTATE_STORAGE_TANK", r.Digester.NumDigestateTanks,
            new Dictionary<string, object?>
            {
                ["volumeM3"] = Math.Round(r.Digester.DigestateStorageVolumeM3 / r.Digester.NumDigestateTanks, 1),
                ["diameterM"] = r.Digester.DigestateTankDiameterM,
                ["totalHeightM"] = r.Digester.DigestateTankHeightM
            },
            new Dictionary<string, object?>(),
            0m));

        // Stage 6 digestate, civil and dispatch
        list.Add(Equipment(runId, "DIG-101", "DIGESTATE_SEPARATOR", 1,
            new Dictionary<string, object?>(),
            new Dictionary<string, object?>
            {
                ["solidCakeTpd"] = r.Bom.DigestateSolidCakeTpd,
                ["liquidLfomTpd"] = r.Bom.DigestateLiquidLfomTpd
            },
            DigestateSeparatorUnitCost));

        list.Add(Equipment(runId, "CIV-101", "CIVIL_WORKS", 1,
            new Dictionary<string, object?>(),
            new Dictionary<string, object?>
            {
                ["excavationM3"] = r.Bom.CivilExcavationM3,
                ["rccConcreteM3"] = r.Bom.CivilRccConcreteM3,
                ["steelRebarTons"] = r.Bom.StructuralSteelRebarTons
            },
            (decimal)r.Bom.CivilRccConcreteM3 * RccRatePerM3 +
            (decimal)r.Bom.CivilExcavationM3 * ExcavationRatePerM3 +
            (decimal)r.Bom.StructuralSteelRebarTons * SteelRatePerTon));

        list.Add(Equipment(runId, "DSP-101", "CBG_DISPATCH", 1,
            new Dictionary<string, object?>(),
            new Dictionary<string, object?>
            {
                ["cbgTonnesPerDay"] = r.Dispatch.CbgTonnesPerDay,
                ["cbgTonnesPerYear"] = r.Dispatch.CbgTonnesPerYear,
                ["tankerPayloadKg"] = r.Dispatch.TankerPayloadKg,
                ["tankerLoadsPerDay"] = r.Dispatch.TankerLoadsPerDay,
                ["fillTimeHoursPerTanker"] = r.Dispatch.FillTimeHoursPerTanker,
                ["bufferHoursAvailable"] = r.Dispatch.BufferHoursAvailable
            },
            CbgDispatchUnitCost));

        return list;
    }

    private static SizedEquipment Equipment(
        Guid runId,
        string tag,
        string type,
        int quantity,
        Dictionary<string, object?> geometry,
        Dictionary<string, object?> duty,
        decimal unitCost) => new()
        {
            Id = Guid.NewGuid(),
            SimulationRunId = runId,
            EquipmentTag = tag,
            EquipmentType = type,
            Quantity = quantity,
            GeometryParamsJson = JsonSerializer.Serialize(geometry, JsonOptions),
            ProcessDutyJson = JsonSerializer.Serialize(duty, JsonOptions),
            UnitCost = unitCost,
            TotalCost = unitCost * quantity
        };

    private List<TechnologyComparisonDto> BuildTechnologyComparison(SimulationRun run)
    {
        var list = new List<TechnologyComparisonDto>();
        foreach (var tech in Enum.GetValues<UpgradingTech>())
        {
            var u = _upgrading.Calculate((double)run.RawBiogasNm3Day, (double)run.Ch4Percent, tech);
            var spec = BiogasApp.Business.Constants.UpgradingSpecs.Get(tech);

            list.Add(new TechnologyComparisonDto
            {
                Technology = tech.ToString().ToUpperInvariant(),
                RecoveryPercent = spec.Recovery * 100.0,
                PurityPercent = spec.Purity * 100.0,
                UpgradingPowerKw = u.UpgradingPowerKw,
                CompressorPowerKw = u.CompressorPowerKw,
                NetCbgKgDay = u.MCbgKgDay
            });
        }

        return list;
    }

    private static FeedstockViewModel ToFeedstockViewModel(Feedstock f) => new()
    {
        Id = f.Id,
        Name = f.Name,
        Category = f.Category,
        TsPercent = f.TsPercent,
        VsPercentOfTs = f.VsPercentOfTs,
        CnRatio = f.CnRatio,
        BmpNm3PerKgVs = f.BmpNm3PerKgVs,
        BulkDensityKgM3 = f.BulkDensityKgM3,
        DegradationFactor = f.DegradationFactor,
        DefaultCostPerTon = f.DefaultCostPerTon
    };
}