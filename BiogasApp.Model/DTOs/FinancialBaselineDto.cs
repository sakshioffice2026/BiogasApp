namespace BiogasApp.Model.DTOs;

public class FinancialBaselineDto
{
    public double CapexTotal { get; set; }

    // OPEX components (annual)
    public double FeedstockCostPerYear { get; set; }
    public double ElectricityCostPerYear { get; set; }
    public double OmPercentOfCapexPerYear { get; set; }
    public double LabourAndOverheadPerYear { get; set; }

    // Revenue drivers
    public double NetCbgKgDay { get; set; }
    public double FomTpd { get; set; }

    public FinancialInputsDto Inputs { get; set; } = new();

    public double MaintenanceCostPerYear => CapexTotal * OmPercentOfCapexPerYear / 100.0;

    public double OpexAnnual =>
        FeedstockCostPerYear + ElectricityCostPerYear + MaintenanceCostPerYear + LabourAndOverheadPerYear;
}