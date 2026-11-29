
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Engine.Models;

public sealed record SizedEquipment(
    string Tag,
    UnitOperationType Type,
    string Description,
    MaterialOfConstruction Material,
    IReadOnlyDictionary<string, double> Parameters);