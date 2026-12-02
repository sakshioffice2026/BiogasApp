using BiogasApp.Database;
using BiogasApp.Database.Entities;
using BiogasApp.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Repositories.Repositories;

public class FeedScenarioRepository : IFeedScenarioRepository
{
    private readonly ApplicationDbContext _db;

    public FeedScenarioRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<FeedScenario>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        _db.FeedScenarios
            .AsNoTracking()
            .Include(s => s.Items)
                .ThenInclude(i => i.Feedstock)
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

    public Task<FeedScenario?> GetAsync(Guid scenarioId, CancellationToken cancellationToken = default) =>
        _db.FeedScenarios
            .AsNoTracking()
            .Include(s => s.Items)
                .ThenInclude(i => i.Feedstock)
            .FirstOrDefaultAsync(s => s.Id == scenarioId, cancellationToken);

    public async Task<FeedScenario> AddAsync(FeedScenario scenario, CancellationToken cancellationToken = default)
    {
        if (scenario.Id == Guid.Empty)
        {
            scenario.Id = Guid.NewGuid();
        }

        scenario.Name = (scenario.Name ?? string.Empty).Trim();

        var existing = await _db.FeedScenarios
            .Where(s => s.ProjectId == scenario.ProjectId)
            .Select(s => s.SortOrder)
            .ToListAsync(cancellationToken);

        scenario.SortOrder = existing.Count == 0 ? 0 : existing.Max() + 1;

        if (existing.Count == 0)
        {
            scenario.IsDesignCase = true;
        }
        else if (scenario.IsDesignCase)
        {
            await ClearDesignCaseAsync(scenario.ProjectId, scenario.Id, cancellationToken);
        }

        foreach (var item in scenario.Items)
        {
            if (item.Id == Guid.Empty)
            {
                item.Id = Guid.NewGuid();
            }

            item.FeedScenarioId = scenario.Id;
            item.Feedstock = null;
        }

        _db.FeedScenarios.Add(scenario);
        await _db.SaveChangesAsync(cancellationToken);
        return scenario;
    }

    public async Task UpdateAsync(FeedScenario scenario, CancellationToken cancellationToken = default)
    {
        var tracked = await _db.FeedScenarios
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == scenario.Id, cancellationToken);

        if (tracked == null)
        {
            throw new InvalidOperationException("Scenario not found.");
        }

        tracked.Name = (scenario.Name ?? string.Empty).Trim();
        tracked.Description = scenario.Description;
        tracked.StartMonth = scenario.StartMonth;
        tracked.EndMonth = scenario.EndMonth;
        tracked.OperatingDays = scenario.OperatingDays;
        tracked.TargetSlurryTsPercent = scenario.TargetSlurryTsPercent;

        _db.FeedScenarioItems.RemoveRange(tracked.Items);
        tracked.Items.Clear();

        foreach (var item in scenario.Items)
        {
            tracked.Items.Add(new FeedScenarioItem
            {
                Id = Guid.NewGuid(),
                FeedScenarioId = tracked.Id,
                FeedstockId = item.FeedstockId,
                DailyTonnageTpd = item.DailyTonnageTpd,
                CustomTsOverride = item.CustomTsOverride,
                CustomVsOverride = item.CustomVsOverride
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (scenario.IsDesignCase && !tracked.IsDesignCase)
        {
            await SetDesignCaseAsync(tracked.ProjectId, tracked.Id, cancellationToken);
        }
    }

    public async Task DeleteAsync(Guid scenarioId, CancellationToken cancellationToken = default)
    {
        var tracked = await _db.FeedScenarios
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == scenarioId, cancellationToken);

        if (tracked == null)
        {
            return;
        }

        var projectId = tracked.ProjectId;
        var wasDesign = tracked.IsDesignCase;

        _db.FeedScenarios.Remove(tracked);
        await _db.SaveChangesAsync(cancellationToken);

        if (wasDesign)
        {
            var next = await _db.FeedScenarios
                .Where(s => s.ProjectId == projectId)
                .OrderBy(s => s.SortOrder)
                .FirstOrDefaultAsync(cancellationToken);

            if (next != null)
            {
                next.IsDesignCase = true;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    public Task<bool> NameExistsAsync(Guid projectId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var trimmed = (name ?? string.Empty).Trim();

        var query = _db.FeedScenarios
            .AsNoTracking()
            .Where(s => s.ProjectId == projectId && s.Name == trimmed);

        if (excludeId.HasValue)
        {
            query = query.Where(s => s.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task SetDesignCaseAsync(Guid projectId, Guid scenarioId, CancellationToken cancellationToken = default)
    {
        var scenarios = await _db.FeedScenarios
            .Where(s => s.ProjectId == projectId)
            .ToListAsync(cancellationToken);

        foreach (var s in scenarios)
        {
            s.IsDesignCase = s.Id == scenarioId;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, SimulationRun>> GetLatestRunsByScenarioAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var runs = await _db.SimulationRuns
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId && r.FeedScenarioId != null)
            .OrderByDescending(r => r.RunVersion)
            .ToListAsync(cancellationToken);

        var latest = new Dictionary<Guid, SimulationRun>();
        foreach (var run in runs)
        {
            var key = run.FeedScenarioId!.Value;
            if (!latest.ContainsKey(key))
            {
                latest[key] = run;
            }
        }

        return latest;
    }

    private async Task ClearDesignCaseAsync(Guid projectId, Guid exceptScenarioId, CancellationToken cancellationToken)
    {
        var others = await _db.FeedScenarios
            .Where(s => s.ProjectId == projectId && s.Id != exceptScenarioId && s.IsDesignCase)
            .ToListAsync(cancellationToken);

        foreach (var s in others)
        {
            s.IsDesignCase = false;
        }
    }
}
