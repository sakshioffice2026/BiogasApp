using BiogasApp.Model.DTOs;

namespace BiogasApp.Repositories.Contracts;

public interface IProposalExport
{
    Task<ProposalResponseDto> ExportProposalAsync(
        ProposalRequestDto request,
        CancellationToken cancellationToken = default);

    Task<byte[]> BuildBomExcelAsync(
        Guid simulationRunId,
        IReadOnlyDictionary<string, decimal>? rateOverrides = null,
        CancellationToken cancellationToken = default);

    Task<byte[]> BuildProposalPdfAsync(
        Guid simulationRunId,
        FinancialMetricsDto metrics,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the CAPEX, OPEX components and revenue drivers for a run,
    /// so risk analysis can re-evaluate the financial model with changed inputs.
    /// </summary>
  

    Task<FinancialBaselineDto> GetFinancialBaselineAsync(
    Guid simulationRunId,
    FinancialInputsDto inputs,
    IReadOnlyDictionary<string, decimal>? rateOverrides = null,
    CancellationToken cancellationToken = default);
}
