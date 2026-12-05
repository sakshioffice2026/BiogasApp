namespace BiogasApp.Repositories.Contracts;

public interface IHazopExport
{
    Task<byte[]?> BuildExcelAsync(Guid studyId, CancellationToken cancellationToken = default);

    Task<byte[]?> BuildPdfAsync(Guid studyId, CancellationToken cancellationToken = default);
}