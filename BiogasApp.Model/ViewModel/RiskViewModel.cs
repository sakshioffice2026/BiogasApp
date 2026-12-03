using BiogasApp.Model.DTOs;

namespace BiogasApp.Model.ViewModel;

public class RiskViewModel
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public Guid? RunId { get; set; }

    /// <summary>False when the project has no simulation run yet.</summary>
    public bool HasRun { get; set; }

    public FinancialInputsDto FinancialInputs { get; set; } = new();
    public FinancialBaselineDto? Baseline { get; set; }

    public List<SensitivityRangeDto> Ranges { get; set; } = SensitivityRequestDto.DefaultRanges();
    public SensitivityResultDto? Result { get; set; }
}