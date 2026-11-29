using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IProjectRepository : IGenericRepository<Project>
{
    Task<IReadOnlyList<Project>> GetActiveAsync(PlantType? plantType = null, CancellationToken cancellationToken = default);

    Task<Project?> GetWithStreamsAsync(long id, CancellationToken cancellationToken = default);

    Task<Project?> GetWithProposalsAsync(long id, CancellationToken cancellationToken = default);

    Task<Project?> GetByCodeAsync(string projectCode, CancellationToken cancellationToken = default);

    Task<Project?> GetByEnquiryIdAsync(long enquiryId, CancellationToken cancellationToken = default);

    Task<string> GenerateProjectCodeAsync(PlantType plantType, CancellationToken cancellationToken = default);
}