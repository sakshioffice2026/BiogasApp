using BiogasApp.Database.Entities;
using BiogasApp.Database.Enums;
using Microsoft.EntityFrameworkCore;

namespace BiogasApp.Database;

public static class SeedData
{
    public static async Task InitializeAsync(ApplicationDbContext context)
    {
        var existingNames = await context.Feedstocks
            .Select(f => f.Name)
            .ToListAsync();

        var feedstocks = new List<Feedstock>
        {
            // AGRO
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Press Mud (Sugarcane Filter Cake)",
                Category = FeedstockCategory.Agro,
                TsPercent = 25.00m,
                VsPercentOfTs = 75.00m,
                CnRatio = 24.00m,
                BmpNm3PerKgVs = 0.3400m,
                BulkDensityKgM3 = 750.00m,
                DegradationFactor = 0.880m,
                DefaultCostPerTon = 450.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Napier Grass",
                Category = FeedstockCategory.Agro,
                TsPercent = 22.00m,
                VsPercentOfTs = 88.00m,
                CnRatio = 32.00m,
                BmpNm3PerKgVs = 0.3800m,
                BulkDensityKgM3 = 400.00m,
                DegradationFactor = 0.820m,
                DefaultCostPerTon = 1200.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Rice Straw",
                Category = FeedstockCategory.Agro,
                TsPercent = 85.00m,
                VsPercentOfTs = 80.00m,
                CnRatio = 65.00m,
                BmpNm3PerKgVs = 0.2500m,
                BulkDensityKgM3 = 120.00m,
                DegradationFactor = 0.550m,
                DefaultCostPerTon = 1800.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Maize Silage",
                Category = FeedstockCategory.Agro,
                TsPercent = 32.00m,
                VsPercentOfTs = 92.00m,
                CnRatio = 35.00m,
                BmpNm3PerKgVs = 0.4000m,
                BulkDensityKgM3 = 650.00m,
                DegradationFactor = 0.850m,
                DefaultCostPerTon = 2200.00m
            },

            // MANURE
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Cattle Dung (Dairy Slurry)",
                Category = FeedstockCategory.Manure,
                TsPercent = 18.00m,
                VsPercentOfTs = 80.00m,
                CnRatio = 20.00m,
                BmpNm3PerKgVs = 0.2800m,
                BulkDensityKgM3 = 980.00m,
                DegradationFactor = 0.900m,
                DefaultCostPerTon = 200.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Chicken Litter",
                Category = FeedstockCategory.Manure,
                TsPercent = 45.00m,
                VsPercentOfTs = 70.00m,
                CnRatio = 10.00m,
                BmpNm3PerKgVs = 0.4200m,
                BulkDensityKgM3 = 600.00m,
                DegradationFactor = 0.800m,
                DefaultCostPerTon = 600.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Buffalo Manure",
                Category = FeedstockCategory.Manure,
                TsPercent = 20.00m,
                VsPercentOfTs = 82.00m,
                CnRatio = 22.00m,
                BmpNm3PerKgVs = 0.3000m,
                BulkDensityKgM3 = 950.00m,
                DegradationFactor = 0.880m,
                DefaultCostPerTon = 250.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Pig Manure",
                Category = FeedstockCategory.Manure,
                TsPercent = 25.00m,
                VsPercentOfTs = 78.00m,
                CnRatio = 16.00m,
                BmpNm3PerKgVs = 0.3500m,
                BulkDensityKgM3 = 970.00m,
                DegradationFactor = 0.870m,
                DefaultCostPerTon = 400.00m
            },

            // INDUSTRIAL
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Food Processing Waste",
                Category = FeedstockCategory.Industrial,
                TsPercent = 20.00m,
                VsPercentOfTs = 90.00m,
                CnRatio = 18.00m,
                BmpNm3PerKgVs = 0.4500m,
                BulkDensityKgM3 = 850.00m,
                DegradationFactor = 0.920m,
                DefaultCostPerTon = 300.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Distillery Spent Wash",
                Category = FeedstockCategory.Industrial,
                TsPercent = 12.00m,
                VsPercentOfTs = 85.00m,
                CnRatio = 12.00m,
                BmpNm3PerKgVs = 0.3000m,
                BulkDensityKgM3 = 1050.00m,
                DegradationFactor = 0.900m,
                DefaultCostPerTon = 100.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Dairy Whey",
                Category = FeedstockCategory.Industrial,
                TsPercent = 6.00m,
                VsPercentOfTs = 95.00m,
                CnRatio = 20.00m,
                BmpNm3PerKgVs = 0.5000m,
                BulkDensityKgM3 = 1030.00m,
                DegradationFactor = 0.950m,
                DefaultCostPerTon = 150.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Brewery Spent Grain",
                Category = FeedstockCategory.Industrial,
                TsPercent = 25.00m,
                VsPercentOfTs = 85.00m,
                CnRatio = 20.00m,
                BmpNm3PerKgVs = 0.3500m,
                BulkDensityKgM3 = 600.00m,
                DegradationFactor = 0.820m,
                DefaultCostPerTon = 500.00m
            },

            // MSW
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Municipal Organic Waste",
                Category = FeedstockCategory.Msw,
                TsPercent = 30.00m,
                VsPercentOfTs = 85.00m,
                CnRatio = 25.00m,
                BmpNm3PerKgVs = 0.3800m,
                BulkDensityKgM3 = 550.00m,
                DegradationFactor = 0.850m,
                DefaultCostPerTon = 800.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Vegetable Market Waste",
                Category = FeedstockCategory.Msw,
                TsPercent = 15.00m,
                VsPercentOfTs = 90.00m,
                CnRatio = 20.00m,
                BmpNm3PerKgVs = 0.4200m,
                BulkDensityKgM3 = 700.00m,
                DegradationFactor = 0.920m,
                DefaultCostPerTon = 300.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Municipal Sewage Sludge",
                Category = FeedstockCategory.Msw,
                TsPercent = 5.00m,
                VsPercentOfTs = 65.00m,
                CnRatio = 8.00m,
                BmpNm3PerKgVs = 0.2200m,
                BulkDensityKgM3 = 1050.00m,
                DegradationFactor = 0.750m,
                DefaultCostPerTon = 100.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Canteen Food Waste",
                Category = FeedstockCategory.Msw,
                TsPercent = 22.00m,
                VsPercentOfTs = 92.00m,
                CnRatio = 17.00m,
                BmpNm3PerKgVs = 0.4800m,
                BulkDensityKgM3 = 800.00m,
                DegradationFactor = 0.930m,
                DefaultCostPerTon = 500.00m
            }
        };

        // Insert only feedstocks that do not already exist
        var newFeedstocks = feedstocks
            .Where(f => !existingNames.Contains(f.Name))
            .ToList();

        if (newFeedstocks.Count > 0)
        {
            await context.Feedstocks.AddRangeAsync(newFeedstocks);
            await context.SaveChangesAsync();
        }

        await SeedHazopRulesAsync(context);
    }

    private static async Task SeedHazopRulesAsync(ApplicationDbContext context)
    {
        var existing = await context.HazopRuleTemplates
            .Select(r => new { r.EquipmentType, r.GuideWord, r.Parameter })
            .ToListAsync();

        var order = 0;

        HazopRuleTemplate R(
            string type, GuideWord gw, HazopParameter p,
            string causes, string consequences, string safeguards,
            string? required, string action, int severity, int likelihood) => new()
            {
                Id = Guid.NewGuid(),
                EquipmentType = type,
                GuideWord = gw,
                Parameter = p,
                DefaultCauses = causes,
                DefaultConsequences = consequences,
                RecommendedSafeguards = safeguards,
                RequiredSafeguardType = required,
                RecommendedAction = action,
                DefaultSeverity = severity,
                DefaultLikelihood = likelihood,
                SourceNote = "Starter template. To be confirmed by a qualified safety engineer.",
                EngineerConfirmed = false,
                IsActive = true,
                SortOrder = ++order
            };

        var rules = new List<HazopRuleTemplate>
        {
            // DIGESTER
            R("Digester", GuideWord.No, HazopParameter.Flow,
                "Feed pump failure. Feed line blocked.",
                "Gas production falls. Digester level drops.",
                "Feed line flow transmitter. Level transmitter.",
                "FlowTransmitter", "Add low-flow alarm on feed line.", 2, 3),
            R("Digester", GuideWord.More, HazopParameter.Pressure,
                "Gas outlet blocked. Downstream valve closed.",
                "Roof stress. Biogas release. Membrane damage.",
                "Pressure transmitter high alarm. PSV.",
                "PSV", "Add PSV and flare tie-in.", 5, 3),
            R("Digester", GuideWord.Less, HazopParameter.Pressure,
                "Gas withdrawal exceeds production. Blower overdraw.",
                "Air ingress. Explosive mixture.",
                "Pressure transmitter low alarm. Vacuum breaker.",
                "VacuumBreaker", "Add vacuum breaker and low-low trip to blower.", 5, 2),
            R("Digester", GuideWord.More, HazopParameter.Level,
                "Excess feed. Outlet blocked.",
                "Overflow. Foam carry-over into gas line.",
                "Level transmitter high alarm. Overflow line.",
                "LevelTransmitter", "Add high-high level switch interlocked to feed pump.", 4, 3),
            R("Digester", GuideWord.Less, HazopParameter.Level,
                "Outlet over-draw. Tank leak.",
                "Gas escape through outlet. Mixer damage.",
                "Level transmitter low alarm.",
                "LevelTransmitter", "Add low-low level trip to discharge pump.", 3, 2),
            R("Digester", GuideWord.More, HazopParameter.Temperature,
                "Heating control failure.",
                "Process upset. Bacterial inhibition.",
                "Temperature transmitter high alarm.",
                "TemperatureTransmitter", "Add high temperature alarm and heating cut-off.", 3, 2),

            // GAS HOLDER
            R("GasHolder", GuideWord.More, HazopParameter.Pressure,
                "Downstream valve closed. Compressor trip.",
                "Membrane stress. Biogas release.",
                "Pressure transmitter high alarm.",
                "PSV", "Add PSV and flare tie-in.", 5, 3),
            R("GasHolder", GuideWord.Less, HazopParameter.Pressure,
                "Blower failure. Feed stopped.",
                "Air ingress. Explosive mixture.",
                "Pressure transmitter low alarm.",
                "VacuumBreaker", "Add low-low trip to compressor.", 5, 2),
            R("GasHolder", GuideWord.No, HazopParameter.Flow,
                "Outlet line blocked.",
                "Digester pressure rises.",
                "Flow transmitter. Pressure transmitter.",
                "FlowTransmitter", "Add line blockage alarm.", 2, 2),
            R("GasHolder", GuideWord.Reverse, HazopParameter.Flow,
                "Compressor stopped. Valve open.",
                "Gas back to digester.",
                "Non-return valve on outlet line.",
                "NonReturnValve", "Add non-return valve.", 3, 3),

            // PUMP
            R("Pump", GuideWord.No, HazopParameter.Flow,
                "Pump trip. Suction blocked. Dry run.",
                "Loss of feed. Pump damage.",
                "Flow transmitter. Pump status signal.",
                "FlowTransmitter", "Add low-flow alarm and dry-run protection.", 3, 3),
            R("Pump", GuideWord.Less, HazopParameter.Flow,
                "Partial blockage. Impeller wear.",
                "Reduced throughput.",
                "Flow transmitter.",
                "FlowTransmitter", "Add low-flow alarm.", 2, 3),
            R("Pump", GuideWord.More, HazopParameter.Pressure,
                "Discharge valve closed. Line blocked.",
                "Line or seal rupture. Spill.",
                "Pressure transmitter high alarm.",
                "PSV", "Add PSV on pump discharge.", 4, 3),
            R("Pump", GuideWord.Reverse, HazopParameter.Flow,
                "Pump stopped. Discharge higher than suction.",
                "Backflow to suction tank.",
                "Non-return valve on discharge.",
                "NonReturnValve", "Add non-return valve on discharge.", 3, 3),

            // COMPRESSOR
            R("Compressor", GuideWord.More, HazopParameter.Pressure,
                "Discharge blocked. Downstream valve closed.",
                "Overpressure. Biogas release.",
                "Pressure transmitter high alarm.",
                "PSV", "Add PSV and high-high trip.", 5, 3),
            R("Compressor", GuideWord.Less, HazopParameter.Pressure,
                "Suction starved. Gas holder low.",
                "Air ingress. Compressor damage.",
                "Pressure transmitter low alarm.",
                "PressureTransmitter", "Add low-low suction pressure trip.", 4, 3),
            R("Compressor", GuideWord.No, HazopParameter.Flow,
                "Suction blocked. Compressor trip.",
                "Gas holder pressure rises.",
                "Flow transmitter.",
                "FlowTransmitter", "Add compressor trip alarm to control room.", 3, 3),
            R("Compressor", GuideWord.More, HazopParameter.Temperature,
                "Cooling failure. High compression ratio.",
                "Seal damage. Gas leak.",
                "Temperature transmitter high alarm.",
                "TemperatureTransmitter", "Add high-high temperature trip.", 4, 3),
            R("Compressor", GuideWord.Reverse, HazopParameter.Flow,
                "Compressor stopped. Valve open.",
                "Gas back to suction.",
                "Non-return valve on discharge.",
                "NonReturnValve", "Add non-return valve on discharge.", 3, 3),

            // SCRUBBER
            R("Scrubber", GuideWord.More, HazopParameter.Pressure,
                "Outlet blocked. Media fouled.",
                "Vessel overpressure. H2S release.",
                "Pressure transmitter high alarm.",
                "PSV", "Add PSV on scrubber.", 5, 2),
            R("Scrubber", GuideWord.OtherThan, HazopParameter.Composition,
                "Media exhausted. Inlet H2S spike.",
                "Downstream corrosion. Off-spec product gas.",
                "H2S analyser.",
                "GasAnalyser", "Add H2S analyser with high alarm.", 4, 3),
            R("Scrubber", GuideWord.No, HazopParameter.Flow,
                "Inlet blocked. Blower failure.",
                "Gas backs up to digester.",
                "Flow transmitter.",
                "FlowTransmitter", "Add low-flow alarm.", 2, 3),

            // HEAT EXCHANGER
            R("HeatExchanger", GuideWord.No, HazopParameter.Flow,
                "Hot water pump failure. Line blocked.",
                "Digester temperature falls.",
                "Flow transmitter. Temperature transmitter low alarm.",
                "FlowTransmitter", "Add low-flow alarm on hot water line.", 2, 3),
            R("HeatExchanger", GuideWord.More, HazopParameter.Temperature,
                "Heating control failure.",
                "Digester overheats. Bacterial inhibition.",
                "Temperature transmitter high alarm.",
                "TemperatureTransmitter", "Add high-high temperature trip and heating cut-off.", 3, 2),
            R("HeatExchanger", GuideWord.Less, HazopParameter.Temperature,
                "Heating source lost.",
                "Reduced gas production.",
                "Temperature transmitter low alarm.",
                "TemperatureTransmitter", "Add low temperature alarm.", 2, 3),
            R("HeatExchanger", GuideWord.More, HazopParameter.Pressure,
                "Thermal expansion. Blocked outlet.",
                "Tube or shell rupture.",
                "Pressure transmitter.",
                "PSV", "Add thermal relief valve.", 3, 2),
        };

        var newRules = rules
            .Where(r => !existing.Any(x =>
                x.EquipmentType == r.EquipmentType
                && x.GuideWord == r.GuideWord
                && x.Parameter == r.Parameter))
            .ToList();

        if (newRules.Count > 0)
        {
            await context.HazopRuleTemplates.AddRangeAsync(newRules);
            await context.SaveChangesAsync();
        }
    }
}