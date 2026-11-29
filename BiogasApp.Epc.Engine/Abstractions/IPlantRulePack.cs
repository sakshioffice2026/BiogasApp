
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Engine.Costing;
using BiogasApp.Epc.Engine.Models;

namespace BiogasApp.Epc.Engine.Abstractions;

public interface IPlantRulePack
{
    PlantType PlantType { get; }

    TrainDefinition SelectTrain(StreamBasis basis);

    IReadOnlyList<SizedEquipment> Size(StreamBasis basis, TrainDefinition train, DesignBasis design, TrainPlan plan);

    IReadOnlyList<BoqLineItem> BuildBoq(IEnumerable<SizedEquipment> equipment, DesignBasis design);
}