using BiogasApp.Database.Enums;
using BiogasApp.Layout.Rules;

namespace BiogasApp.Epc.Business.Layout;

public sealed class EpcClearanceRuleProvider : IClearanceRuleProvider
{
    private const string Note = "Assumed EPC planning value. Engineer to confirm.";

    private static readonly Guid EpcRuleSetId = new("e9c00000-0000-0000-0000-000000000001");

    private static readonly Dictionary<(HazardClass, HazardClass), double> Distances = new()
    {
        [(HazardClass.Tank, HazardClass.Tank)] = 1.5,
        [(HazardClass.Tank, HazardClass.Building)] = 3.0,
        [(HazardClass.Tank, HazardClass.Electrical)] = 5.0,
        [(HazardClass.Tank, HazardClass.OpenYard)] = 3.0,
        [(HazardClass.Tank, HazardClass.Other)] = 2.0,

        [(HazardClass.Building, HazardClass.Building)] = 3.0,
        [(HazardClass.Building, HazardClass.Electrical)] = 3.0,
        [(HazardClass.Building, HazardClass.OpenYard)] = 3.0,
        [(HazardClass.Building, HazardClass.Other)] = 2.0,

        [(HazardClass.Electrical, HazardClass.Electrical)] = 1.5,
        [(HazardClass.Electrical, HazardClass.OpenYard)] = 5.0,
        [(HazardClass.Electrical, HazardClass.Other)] = 3.0,

        [(HazardClass.OpenYard, HazardClass.OpenYard)] = 2.0,
        [(HazardClass.OpenYard, HazardClass.Other)] = 2.0,

        [(HazardClass.Other, HazardClass.Other)] = 1.5,

        [(HazardClass.Tank, HazardClass.Boundary)] = 3.0,
        [(HazardClass.Building, HazardClass.Boundary)] = 3.0,
        [(HazardClass.Electrical, HazardClass.Boundary)] = 3.0,
        [(HazardClass.OpenYard, HazardClass.Boundary)] = 3.0,
        [(HazardClass.Other, HazardClass.Boundary)] = 3.0,

        [(HazardClass.Tank, HazardClass.Road)] = 1.5,
        [(HazardClass.Building, HazardClass.Road)] = 1.5,
        [(HazardClass.Electrical, HazardClass.Road)] = 3.0,
        [(HazardClass.OpenYard, HazardClass.Road)] = 1.0,
        [(HazardClass.Other, HazardClass.Road)] = 1.0,

        [(HazardClass.Tank, HazardClass.Receptor)] = 15.0,
        [(HazardClass.OpenYard, HazardClass.Receptor)] = 30.0,
        [(HazardClass.Building, HazardClass.Receptor)] = 5.0,
        [(HazardClass.Electrical, HazardClass.Receptor)] = 5.0,
        [(HazardClass.Other, HazardClass.Receptor)] = 10.0
    };

    private static readonly Dictionary<string, (double Value, string Unit)> Settings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["road_main_width_m"] = (4.5, "m"),
            ["road_heavy_width_m"] = (6.0, "m")
        };

    public Guid RuleSetId => EpcRuleSetId;

    public int RuleSetVersion => 1;

    public ClearanceRuleValue? GetRule(HazardClass from, HazardClass to, double? capacityL = null)
    {
        if (Distances.TryGetValue((from, to), out var distance)
            || Distances.TryGetValue((to, from), out distance))
        {
            return new ClearanceRuleValue(distance, RuleStatus.Assumed, Note);
        }

        return null;
    }

    public ClearanceSettingValue? GetSetting(string key)
        => Settings.TryGetValue(key, out var setting)
            ? new ClearanceSettingValue(key, setting.Value, setting.Unit, RuleStatus.Assumed, Note)
            : null;
}
