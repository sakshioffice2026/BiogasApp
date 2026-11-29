using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Repositories.Contracts;

public interface IEnquiryRepository : IGenericRepository<Enquiry>
{
    Task<IReadOnlyList<Enquiry>> GetActiveAsync(PlantType? plantType = null, EnquiryStatus? status = null, CancellationToken cancellationToken = default);

    Task<Enquiry?> GetWithStreamsAsync(long id, CancellationToken cancellationToken = default);

    Task<Enquiry?> GetWithProposalsAsync(long id, CancellationToken cancellationToken = default);

    Task<Enquiry?> GetByEnquiryNoAsync(string enquiryNo, CancellationToken cancellationToken = default);

    Task<string> GenerateEnquiryNoAsync(PlantType plantType, CancellationToken cancellationToken = default);

    Task ReplaceStreamsAsync(long enquiryId, IEnumerable<EnquiryStream> streams, CancellationToken cancellationToken = default);


    Task<EnquiryStream?> GetStreamAsync(long enquiryId, long streamId, CancellationToken cancellationToken = default);

    Task UpdateStreamAsync(EnquiryStream stream, CancellationToken cancellationToken = default);
}