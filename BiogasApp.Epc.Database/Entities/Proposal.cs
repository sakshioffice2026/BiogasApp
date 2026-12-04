using BiogasApp.Epc.Database.Enums;
using BiogasApp.Utilities;

namespace BiogasApp.Epc.Database.Entities;

public class Proposal : BaseEntity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public long? ProjectId { get; set; }

    public long? EnquiryId { get; set; }

    public string ProposalNo { get; set; } = string.Empty;

    public int VersionNo { get; set; } = 1;

    public ProposalStatus Status { get; set; } = ProposalStatus.Draft;

    public string CurrencyCode { get; set; } = "INR";

    public decimal TotalCost { get; set; }

    public string? Notes { get; set; }

    public Project? Project { get; set; }

    public Enquiry? Enquiry { get; set; }

    public ICollection<TreatmentTrain> Trains { get; set; } = new List<TreatmentTrain>();

    public ICollection<BoqLine> BoqLines { get; set; } = new List<BoqLine>();

    public ICollection<ProposalLineItem> LineItems { get; set; } = new List<ProposalLineItem>();

    public ICollection<ProposalStatusHistory> StatusHistory { get; set; } = new List<ProposalStatusHistory>();
}