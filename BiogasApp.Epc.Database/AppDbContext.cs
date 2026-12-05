using BiogasApp.Epc.Database.Entities;
using BiogasApp.Utilities;
using Microsoft.EntityFrameworkCore;
namespace BiogasApp.Epc.Database.Context;

public class AppDbContext : DbContext
{
    private readonly ITenantContext? _tenant;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ITenantContext? tenant = null) : base(options)
    {
        _tenant = tenant;
    }

    private Guid? CurrentTenantId => _tenant?.TenantId;

    private bool AllTenants => _tenant?.ViewAllTenants ?? false;

    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<EnquiryStream> EnquiryStreams => Set<EnquiryStream>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<WastewaterStream> WastewaterStreams => Set<WastewaterStream>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<ProposalLineItem> ProposalLineItems => Set<ProposalLineItem>();
    public DbSet<ProposalStatusHistory> ProposalStatusHistories => Set<ProposalStatusHistory>();
    public DbSet<TreatmentTrain> TreatmentTrains => Set<TreatmentTrain>();
    public DbSet<UnitOperation> UnitOperations => Set<UnitOperation>();
    public DbSet<EquipmentItem> EquipmentItems => Set<EquipmentItem>();
    public DbSet<BoqLine> BoqLines => Set<BoqLine>();
    public DbSet<DrawingRecord> DrawingRecords => Set<DrawingRecord>();
    public DbSet<DesignRule> DesignRules => Set<DesignRule>();
    public DbSet<RateCard> RateCards => Set<RateCard>();
    public DbSet<SiteAssessment> SiteAssessments => Set<SiteAssessment>();
    public DbSet<SiteReceptor> SiteReceptors => Set<SiteReceptor>();
    public DbSet<SiteNoBuildZone> SiteNoBuildZones => Set<SiteNoBuildZone>();

    public DbSet<SiteLayout> SiteLayouts => Set<SiteLayout>();
    public DbSet<SiteLayoutItem> SiteLayoutItems => Set<SiteLayoutItem>();

    public DbSet<PidDiagram> PidDiagrams => Set<PidDiagram>();
    public DbSet<PidNode> PidNodes => Set<PidNode>();
    public DbSet<PidLine> PidLines => Set<PidLine>();
    public DbSet<PidValve> PidValves => Set<PidValve>();
    public DbSet<PidInstrument> PidInstruments => Set<PidInstrument>();
    public DbSet<PidRevision> PidRevisions => Set<PidRevision>();
    public DbSet<HazopStudy> HazopStudies => Set<HazopStudy>();
    public DbSet<HazopNode> HazopNodes => Set<HazopNode>();
    public DbSet<HazopDeviation> HazopDeviations => Set<HazopDeviation>();
    public DbSet<HazopAction> HazopActions => Set<HazopAction>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Enquiry>(e =>
        {
            e.ToTable("epc_enquiries");
            e.HasIndex(x => x.EnquiryNo).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.PlantType);
            e.Property(x => x.EnquiryNo).HasMaxLength(30);
            e.Property(x => x.ClientName).HasMaxLength(200);
            e.Property(x => x.EnquiryDate)
                .HasColumnType("date");
            e.Property(x => x.ContactPerson).HasMaxLength(150);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.ProjectName).HasMaxLength(200);
            e.Property(x => x.SiteLocation).HasMaxLength(250);
            e.Property(x => x.Remarks).HasMaxLength(1000);
            e.Property(x => x.PlantType).HasConversion<byte>();
            e.Property(x => x.IndustryType).HasConversion<byte>();
            e.HasQueryFilter(x => !x.IsDeleted && (AllTenants || x.TenantId == CurrentTenantId));
        });

        modelBuilder.Entity<EnquiryStream>(e =>
        {
            e.ToTable("epc_enquiry_streams");
            e.Property(x => x.StreamName).HasMaxLength(150);
            e.Property(x => x.FlowM3PerDay).HasColumnName("flow_m3_per_day").HasPrecision(12, 2);
            e.Property(x => x.CodMgL).HasPrecision(12, 2);
            e.Property(x => x.BodMgL).HasPrecision(12, 2);
            e.Property(x => x.TssMgL).HasPrecision(12, 2);
            e.Property(x => x.TdsMgL).HasPrecision(12, 2);
            e.Property(x => x.OilGreaseMgL).HasPrecision(12, 2);
            e.Property(x => x.Ph).HasPrecision(4, 2);
            e.Property(x => x.TemperatureC).HasPrecision(5, 2);
            e.HasOne(x => x.Enquiry)
                .WithMany(p => p.Streams)
                .HasForeignKey(x => x.EnquiryId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.ToTable("epc_projects");
            e.HasIndex(x => x.ProjectCode).IsUnique();
            e.Property(x => x.ProjectCode).HasMaxLength(30);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.ClientName).HasMaxLength(200);
            e.Property(x => x.SiteLocation).HasMaxLength(250);
            e.Property(x => x.Remarks).HasMaxLength(1000);
            e.Property(x => x.PlantType).HasConversion<byte>();
            e.Property(x => x.IndustryType).HasConversion<byte>();
            e.HasOne(x => x.Enquiry)
                .WithMany()
                .HasForeignKey(x => x.EnquiryId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.SourceProposal)
                .WithMany()
                .HasForeignKey(x => x.SourceProposalId);
            e.HasQueryFilter(x => !x.IsDeleted && (AllTenants || x.TenantId == CurrentTenantId));
        });

        modelBuilder.Entity<WastewaterStream>(e =>
        {
            e.ToTable("epc_wastewater_streams");
            e.Property(x => x.StreamName).HasMaxLength(150);
            e.Property(x => x.FlowM3PerDay).HasColumnName("flow_m3_per_day").HasPrecision(12, 2);
            e.Property(x => x.CodMgL).HasPrecision(12, 2);
            e.Property(x => x.BodMgL).HasPrecision(12, 2);
            e.Property(x => x.TssMgL).HasPrecision(12, 2);
            e.Property(x => x.TdsMgL).HasPrecision(12, 2);
            e.Property(x => x.OilGreaseMgL).HasPrecision(12, 2);
            e.Property(x => x.Ph).HasPrecision(4, 2);
            e.Property(x => x.TemperatureC).HasPrecision(5, 2);
            e.HasOne(x => x.Project)
                .WithMany(p => p.Streams)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<Proposal>(e =>
        {
            e.ToTable("epc_proposals");
            e.HasIndex(x => new { x.ProposalNo, x.VersionNo }).IsUnique();
            e.Property(x => x.ProposalNo).HasMaxLength(40);
            e.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength();
            e.Property(x => x.TotalCost).HasPrecision(16, 2);
            e.Property(x => x.Notes).HasColumnType("text");
            e.Property(x => x.Status).HasConversion<byte>();
            e.HasOne(x => x.Project)
                .WithMany(p => p.Proposals)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Enquiry)
                .WithMany(p => p.Proposals)
                .HasForeignKey(x => x.EnquiryId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
        });

        modelBuilder.Entity<ProposalLineItem>(e =>
        {
            e.ToTable("epc_proposal_line_items");
            e.HasIndex(x => x.ProposalId);
            e.HasIndex(x => x.Category);
            e.Property(x => x.Category).HasConversion<byte>();
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.Unit).HasMaxLength(20);
            e.Property(x => x.Quantity).HasPrecision(14, 3);
            e.Property(x => x.Rate).HasPrecision(14, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2).ValueGeneratedOnAddOrUpdate();
            e.HasOne(x => x.Proposal)
                .WithMany(p => p.LineItems)
                .HasForeignKey(x => x.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProposalStatusHistory>(e =>
        {
            e.ToTable("epc_proposal_status_history");
            e.HasIndex(x => x.ProposalId);
            e.Property(x => x.FromStatus).HasConversion<byte?>();
            e.Property(x => x.ToStatus).HasConversion<byte>();
            e.Property(x => x.ChangedBy).HasMaxLength(100);
            e.Property(x => x.Remarks).HasMaxLength(500);
            e.HasOne(x => x.Proposal)
                .WithMany(p => p.StatusHistory)
                .HasForeignKey(x => x.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TreatmentTrain>(e =>
        {
            e.ToTable("epc_treatment_trains");
            e.Property(x => x.TrainName).HasMaxLength(150);
            e.HasOne(x => x.Proposal)
                .WithMany(p => p.Trains)
                .HasForeignKey(x => x.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UnitOperation>(e =>
        {
            e.ToTable("epc_unit_operations");
            e.HasIndex(x => new { x.TrainId, x.SequenceNo }).IsUnique();
            e.Property(x => x.UnitType).HasConversion<byte>();
            e.HasOne(x => x.Train)
                .WithMany(t => t.UnitOperations)
                .HasForeignKey(x => x.TrainId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EquipmentItem>(e =>
        {
            e.ToTable("epc_equipment_items");
            e.Property(x => x.TagNo).HasMaxLength(30);
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.Material).HasConversion<byte>();
            e.Property(x => x.ParametersJson).HasColumnType("json");
            e.HasOne(x => x.UnitOperation)
                .WithMany(u => u.EquipmentItems)
                .HasForeignKey(x => x.UnitOperationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BoqLine>(e =>
        {
            e.ToTable("epc_boq_lines");
            e.HasIndex(x => x.Category);
            e.Property(x => x.Category).HasConversion<byte>();
            e.Property(x => x.TagNo).HasMaxLength(30);
            e.Property(x => x.ItemDescription).HasMaxLength(300);
            e.Property(x => x.Unit).HasMaxLength(20);
            e.Property(x => x.Quantity).HasPrecision(14, 3);
            e.Property(x => x.Rate).HasPrecision(14, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2).ValueGeneratedOnAddOrUpdate();
            e.HasOne(x => x.Proposal)
                .WithMany(p => p.BoqLines)
                .HasForeignKey(x => x.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.EquipmentItem)
                .WithMany(i => i.BoqLines)
                .HasForeignKey(x => x.EquipmentItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DrawingRecord>(e =>
        {
            e.ToTable("epc_drawing_records");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.Property(x => x.DrawingNo).HasMaxLength(50);
            e.Property(x => x.FileName).HasMaxLength(250);
            e.Property(x => x.FilePath).HasMaxLength(500);
            e.Property(x => x.DrawingType).HasConversion<byte>();
            e.Property(x => x.Title).HasMaxLength(250);
            e.Property(x => x.GeneratedBy).HasMaxLength(100);
            e.HasIndex(x => new { x.ProjectId, x.DrawingType });
            e.HasOne(x => x.Project)
                .WithMany(p => p.Drawings)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SiteAssessment>(e =>
        {
            e.ToTable("epc_site_assessments");
            e.HasIndex(x => x.ProjectId).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Latitude).HasPrecision(10, 7);
            e.Property(x => x.Longitude).HasPrecision(10, 7);
            e.Property(x => x.PlotCornersJson).HasColumnType("longtext");
            e.Property(x => x.PlotAreaM2).HasColumnName("plot_area_m2").HasPrecision(14, 2);
            e.Property(x => x.GateOffsetM).HasPrecision(10, 2);
            e.Property(x => x.NorthAngleDeg).HasPrecision(6, 2);
            e.Property(x => x.WindFromDeg).HasPrecision(6, 2);
            e.Property(x => x.SlopeDirectionDeg).HasPrecision(6, 2);
            e.Property(x => x.PowerSideDeg).HasPrecision(6, 2);
            e.Property(x => x.GasOfftakeSideDeg).HasPrecision(6, 2);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne(x => x.Project)
                    .WithMany()
                    .HasForeignKey(x => x.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
        });

        modelBuilder.Entity<SiteReceptor>(e =>
        {
            e.ToTable("epc_site_receptors");
            e.HasIndex(x => x.SiteAssessmentId);
            e.Property(x => x.ReceptorType).HasConversion<byte>();
            e.Property(x => x.Source).HasConversion<byte>();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Latitude).HasPrecision(10, 7);
            e.Property(x => x.Longitude).HasPrecision(10, 7);
            e.Property(x => x.DistanceFromPlotM).HasPrecision(10, 2);
            e.HasOne(x => x.SiteAssessment)
                .WithMany(p => p.Receptors)
                .HasForeignKey(x => x.SiteAssessmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SiteNoBuildZone>(e =>
        {
            e.ToTable("epc_site_no_build_zones");
            e.HasIndex(x => x.SiteAssessmentId);
            e.Property(x => x.Reason).HasConversion<byte>();
            e.Property(x => x.PolygonJson).HasColumnType("longtext");
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.SiteAssessment)
                .WithMany(p => p.NoBuildZones)
                .HasForeignKey(x => x.SiteAssessmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<SiteLayout>(e =>
        {
            e.ToTable("epc_site_layouts");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => new { x.ProjectId, x.VersionNo }).IsUnique();
            e.Property(x => x.RoadsJson).HasColumnType("longtext");
            e.Property(x => x.WarningsJson).HasColumnType("longtext");
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.Project)
                .WithMany()
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SiteLayoutItem>(e =>
        {
            e.ToTable("epc_site_layout_items");
            e.HasIndex(x => x.SiteLayoutId);
            e.Property(x => x.TagNo).HasMaxLength(50);
            e.Property(x => x.X).HasColumnName("x").HasPrecision(12, 3);
            e.Property(x => x.Y).HasColumnName("y").HasPrecision(12, 3);
            e.Property(x => x.RotationDeg).HasPrecision(6, 2);
            e.HasOne(x => x.SiteLayout)
                .WithMany(p => p.Items)
                .HasForeignKey(x => x.SiteLayoutId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PidDiagram>(e =>
        {
            e.ToTable("epc_pid_diagrams");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => new { x.ProjectId, x.RevisionNo }).IsUnique();
            e.Property(x => x.DrawingNo).HasMaxLength(50);
            e.Property(x => x.Title).HasMaxLength(250);
            e.Property(x => x.ApprovedBy).HasMaxLength(150);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.Project)
                .WithMany()
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PidNode>(e =>
        {
            e.ToTable("epc_pid_nodes");
            e.HasIndex(x => x.PidDiagramId);
            e.Property(x => x.TagNo).HasMaxLength(50);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.X).HasColumnName("x").HasPrecision(12, 3);
            e.Property(x => x.Y).HasColumnName("y").HasPrecision(12, 3);
            e.Property(x => x.RotationDeg).HasPrecision(6, 2);
            e.HasOne(x => x.PidDiagram)
                .WithMany(p => p.Nodes)
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.EquipmentItem)
                .WithMany()
                .HasForeignKey(x => x.EquipmentItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PidLine>(e =>
        {
            e.ToTable("epc_pid_lines");
            e.HasIndex(x => x.PidDiagramId);
            e.Property(x => x.LineNo).HasMaxLength(50);
            e.Property(x => x.NominalSizeMm).HasPrecision(10, 2);
            e.Property(x => x.Material).HasMaxLength(50);
            e.Property(x => x.PointsJson).HasColumnType("longtext");
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.PidDiagram)
                .WithMany(p => p.Lines)
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.FromNode)
                .WithMany()
                .HasForeignKey(x => x.FromNodeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToNode)
                .WithMany()
                .HasForeignKey(x => x.ToNodeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PidValve>(e =>
        {
            e.ToTable("epc_pid_valves");
            e.HasIndex(x => x.PidDiagramId);
            e.Property(x => x.TagNo).HasMaxLength(50);
            e.Property(x => x.NominalSizeMm).HasPrecision(10, 2);
            e.Property(x => x.PositionOnLine).HasPrecision(5, 4);
            e.Property(x => x.X).HasColumnName("x").HasPrecision(12, 3);
            e.Property(x => x.Y).HasColumnName("y").HasPrecision(12, 3);
            e.Property(x => x.RotationDeg).HasPrecision(6, 2);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.PidDiagram)
                .WithMany(p => p.Valves)
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PidLine)
                .WithMany()
                .HasForeignKey(x => x.PidLineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PidInstrument>(e =>
        {
            e.ToTable("epc_pid_instruments");
            e.HasIndex(x => x.PidDiagramId);
            e.Property(x => x.TagNo).HasMaxLength(50);
            e.Property(x => x.Service).HasMaxLength(200);
            e.Property(x => x.RangeMin).HasPrecision(14, 3);
            e.Property(x => x.RangeMax).HasPrecision(14, 3);
            e.Property(x => x.Unit).HasMaxLength(20);
            e.Property(x => x.X).HasColumnName("x").HasPrecision(12, 3);
            e.Property(x => x.Y).HasColumnName("y").HasPrecision(12, 3);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.PidDiagram)
                .WithMany(p => p.Instruments)
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PidLine)
                .WithMany()
                .HasForeignKey(x => x.PidLineId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.PidNode)
                .WithMany()
                .HasForeignKey(x => x.PidNodeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PidRevision>(e =>
        {
            e.ToTable("epc_pid_revisions");
            e.HasIndex(x => x.PidDiagramId);
            e.Property(x => x.Remarks).HasMaxLength(1000);
            e.Property(x => x.SnapshotJson).HasColumnType("longtext");
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            e.HasOne(x => x.PidDiagram)
                .WithMany(p => p.Revisions)
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HazopStudy>(e =>
        {
            e.ToTable("epc_hazop_studies");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => new { x.PidDiagramId, x.StudyRevisionNo }).IsUnique();
            e.HasIndex(x => x.TenantId);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Remarks).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.ApprovedBy).HasMaxLength(150);
            e.HasOne(x => x.PidDiagram)
                .WithMany()
                .HasForeignKey(x => x.PidDiagramId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PidRevision)
                .WithMany()
                .HasForeignKey(x => x.PidRevisionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HazopNode>(e =>
        {
            e.ToTable("epc_hazop_nodes");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => new { x.HazopStudyId, x.NodeNo });
            e.HasIndex(x => x.TenantId);
            e.Property(x => x.Tag).HasMaxLength(50);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.EquipmentType).HasMaxLength(100);
            e.Property(x => x.DesignIntent).HasMaxLength(500);
            e.Property(x => x.DesignConditions).HasMaxLength(500);
            e.Property(x => x.LineNos).HasMaxLength(500);
            e.HasOne(x => x.HazopStudy)
                .WithMany(s => s.Nodes)
                .HasForeignKey(x => x.HazopStudyId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PidNode)
                .WithMany()
                .HasForeignKey(x => x.PidNodeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HazopDeviation>(e =>
        {
            e.ToTable("epc_hazop_deviations");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => new { x.HazopNodeId, x.SortOrder });
            e.HasIndex(x => x.TenantId);
            e.HasIndex(x => x.RuleTemplateId);
            e.Property(x => x.GuideWord).HasConversion<byte>();
            e.Property(x => x.Parameter).HasConversion<byte>();
            e.Property(x => x.RiskLevel).HasConversion<byte>();
            e.Property(x => x.Deviation).HasMaxLength(200);
            e.Property(x => x.Causes).HasMaxLength(1000);
            e.Property(x => x.Consequences).HasMaxLength(1000);
            e.Property(x => x.Safeguards).HasMaxLength(1000);
            e.Property(x => x.MissingSafeguardNote).HasMaxLength(500);
            e.Property(x => x.RecommendedAction).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.HazopNode)
                .WithMany(n => n.Deviations)
                .HasForeignKey(x => x.HazopNodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HazopAction>(e =>
        {
            e.ToTable("epc_hazop_actions");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
            e.HasIndex(x => x.HazopDeviationId);
            e.HasIndex(x => x.TenantId);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Owner).HasMaxLength(150);
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.ClosureRemarks).HasMaxLength(500);
            e.Property(x => x.ClosedBy).HasMaxLength(150);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.HazopDeviation)
                .WithMany(d => d.Actions)
                .HasForeignKey(x => x.HazopDeviationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DesignRule>(e =>
        {
            e.ToTable("epc_design_rules");
            e.HasIndex(x => x.RuleCode).IsUnique();
            e.HasIndex(x => new { x.PlantType, x.Category });
            e.Property(x => x.PlantType).HasConversion<byte>();
            e.Property(x => x.Category).HasMaxLength(30);
            e.Property(x => x.RuleCode).HasMaxLength(80);
            e.Property(x => x.Parameter).HasMaxLength(80);
            e.Property(x => x.AppliesTo).HasMaxLength(100);
            e.Property(x => x.MinValue).HasPrecision(16, 4);
            e.Property(x => x.MaxValue).HasPrecision(16, 4);
            e.Property(x => x.Unit).HasMaxLength(30);
            e.Property(x => x.Authority).HasMaxLength(60);
            e.Property(x => x.SourceReference).HasMaxLength(300);
            e.Property(x => x.Remarks).HasMaxLength(500);
        });

        modelBuilder.Entity<RateCard>(e =>
        {
            e.ToTable("epc_rate_cards");
            e.HasIndex(x => new { x.ItemCode, x.EffectiveFrom }).IsUnique();
            e.Property(x => x.ItemCode).HasMaxLength(40);
            e.Property(x => x.Description).HasMaxLength(250);
            e.Property(x => x.Unit).HasMaxLength(20);
            e.Property(x => x.Rate).HasPrecision(14, 2);
            e.Property(x => x.EffectiveFrom).HasColumnType("date");
            e.HasQueryFilter(x => AllTenants || x.TenantId == CurrentTenantId);
        });
    }


    public override int SaveChanges()
    {
        StampUpdatedAt();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampUpdatedAt();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampUpdatedAt()
    {
        var modified = ChangeTracker.Entries<BaseEntity>()
            .Where(x => x.State == EntityState.Modified);

        foreach (var entry in modified)
        {
            entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        StampTenant();
    }

    private void StampTenant()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.TenantId == Guid.Empty)
                {
                    entry.Entity.TenantId = CurrentTenantId
                        ?? throw new InvalidOperationException(
                            $"No tenant available for new {entry.Metadata.ClrType.Name}.");
                }
                else if (!AllTenants
                    && CurrentTenantId.HasValue
                    && entry.Entity.TenantId != CurrentTenantId.Value)
                {
                    throw new InvalidOperationException(
                        $"Cannot create {entry.Metadata.ClrType.Name} for another tenant.");
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.TenantId).IsModified = false;
            }
        }
    }
}