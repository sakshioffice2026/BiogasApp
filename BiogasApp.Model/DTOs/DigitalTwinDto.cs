namespace BiogasApp.Model.DTOs;

public class DigitalTwinDto
{
    public DigitalTwinProjectDto Project { get; set; } = new();
    public List<TwinLifecycleStepDto> Lifecycle { get; set; } = new();
    public TwinNextActionDto NextAction { get; set; } = new();
    public int PendingApprovals { get; set; }
    public decimal ProgressPercent { get; set; }

    public TwinKpiDto Kpis { get; set; } = new();
    public TwinEquivalentsDto Equivalents { get; set; } = new();

    public List<TwinEquipmentDto> Equipment { get; set; } = new();
    public List<TwinFlowDto> Flows { get; set; } = new();

    public TwinWhatIfDto WhatIf { get; set; } = new();
    public List<TwinTechOptionDto> TechOptions { get; set; } = new();
    public List<TwinScenarioDto> Scenarios { get; set; } = new();

    public TwinSankeyDto Sankey { get; set; } = new();
    public TwinFinancialsDto Financials { get; set; } = new();
    public List<TwinBomNodeDto> Bom { get; set; } = new();

    public List<TwinComplianceCheckDto> Compliance { get; set; } = new();
    public TwinRuleSummaryDto RuleSummary { get; set; } = new();
    public List<TwinActivityDto> Activity { get; set; } = new();
    public List<TwinMapPointDto> MapPoints { get; set; } = new();
    public List<TwinSeasonPointDto> Seasonal { get; set; } = new();
    public List<TwinDocumentDto> Documents { get; set; } = new();
    public List<TwinTourStepDto> Tour { get; set; } = new();

    public bool IsLiveData { get; set; }
}

public class DigitalTwinProjectDto
{
    public Guid? ProjectId { get; set; }
    public Guid? RunId { get; set; }
    public string Name { get; set; } = "Valor Bioenergy — 12 TPD CBG Plant";
    public string ClientName { get; set; } = "Valor Bioenergy";
    public string ClientBadge { get; set; } = "VB";
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = "Simulated";
    public decimal FeedTpd { get; set; }
    public decimal TsPercent { get; set; } = 12m;
    public List<TwinFeedstockShareDto> FeedstockMix { get; set; } = new();
    public List<TwinProjectOptionDto> Projects { get; set; } = new();
}

public class TwinProjectOptionDto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class TwinFeedstockShareDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public decimal Percent { get; set; }
    public decimal YieldNm3PerTonne { get; set; }
}

public class TwinLifecycleStepDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string State { get; set; } = "upcoming";
    public string Owner { get; set; } = string.Empty;
    public DateTime? Date { get; set; }
    public string? Url { get; set; }
}

public class TwinNextActionDto
{
    public string Label { get; set; } = string.Empty;
    public string? Url { get; set; }
}

public class TwinKpiDto
{
    public decimal NetCbgKgDay { get; set; }
    public decimal AnnualRevenueCr { get; set; }
    public decimal PaybackYears { get; set; }
    public decimal IrrPercent { get; set; }
    public decimal Co2AvoidedTonnesYear { get; set; }
    public decimal RawBiogasNm3Day { get; set; }
    public decimal CapexCr { get; set; }
    public decimal OpexCrYear { get; set; }
    public decimal CbgPriceInrPerKg { get; set; } = 55m;
}

public class TwinEquivalentsDto
{
    public int TreesPlanted { get; set; }
    public int CarsOffRoad { get; set; }
    public int BusesFuelledPerDay { get; set; }
}

public class TwinEquipmentDto
{
    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Capacity { get; set; } = string.Empty;
    public decimal PowerKw { get; set; }
    public decimal CapexCr { get; set; }
    public string Status { get; set; } = "Designed";
    public decimal FlowTpd { get; set; }
    public Guid? PidDiagramId { get; set; }
    public string? DatasheetUrl { get; set; }
    public TwinPositionDto Pfd { get; set; } = new();
    public TwinPositionDto Pid { get; set; } = new();
    public TwinPositionDto Layout { get; set; } = new();
    public TwinPositionDto Iso { get; set; } = new();
}

public class TwinPositionDto
{
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    public double D { get; set; }
    public string Shape { get; set; } = "rect";
}

public class TwinFlowDto
{
    public string FromTag { get; set; } = string.Empty;
    public string ToTag { get; set; } = string.Empty;
    public string Medium { get; set; } = "feed";
    public decimal Rate { get; set; }
    public string Unit { get; set; } = "TPD";
}

public class TwinWhatIfDto
{
    public decimal MinFeedTpd { get; set; } = 20m;
    public decimal MaxFeedTpd { get; set; } = 1200m;
    public decimal BaseFeedTpd { get; set; }
    public decimal MinTs { get; set; } = 6m;
    public decimal MaxTs { get; set; } = 20m;
    public decimal BaseTs { get; set; } = 12m;
    public decimal CbgKgPerTonneFeed { get; set; }
    public decimal CapexCrPerTpdCbg { get; set; } = 10m;
    public decimal OpexShare { get; set; } = 0.35m;
    public decimal Co2KgPerKgCbg { get; set; } = 2.7m;
    public decimal ByProductRevenueShare { get; set; } = 0.2m;
    public List<TwinFeedstockShareDto> Feedstocks { get; set; } = new();
}

public class TwinTechOptionDto
{
    public string Technology { get; set; } = string.Empty;
    public decimal RecoveryPercent { get; set; }
    public decimal PurityPercent { get; set; }
    public decimal UpgradingPowerKw { get; set; }
    public decimal CompressorPowerKw { get; set; }
    public decimal NetCbgKgDay { get; set; }
    public decimal CapexCr { get; set; }
    public decimal PaybackYears { get; set; }
    public bool IsWinner { get; set; }
}

public class TwinScenarioDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal FeedMultiplier { get; set; } = 1m;
    public decimal YieldMultiplier { get; set; } = 1m;
    public decimal PriceInrPerKg { get; set; } = 55m;
}

public class TwinSankeyDto
{
    public List<TwinSankeyNodeDto> Nodes { get; set; } = new();
    public List<TwinSankeyLinkDto> Links { get; set; } = new();
}

public class TwinSankeyNodeDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
}

public class TwinSankeyLinkDto
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Unit { get; set; } = "kW";
}

public class TwinFinancialsDto
{
    public decimal TotalCapexCr { get; set; }
    public List<TwinCostSliceDto> CapexBreakdown { get; set; } = new();
    public List<TwinCostSliceDto> OpexSummary { get; set; } = new();
    public List<TwinCashFlowPointDto> CashFlow { get; set; } = new();
    public int? BreakEvenYear { get; set; }
    public decimal IrrPercent { get; set; }
    public decimal NpvCr { get; set; }
}

public class TwinCostSliceDto
{
    public string Label { get; set; } = string.Empty;
    public decimal ValueCr { get; set; }
}

public class TwinCashFlowPointDto
{
    public int Year { get; set; }
    public decimal NetCr { get; set; }
    public decimal CumulativeCr { get; set; }
}

public class TwinBomNodeDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Tag { get; set; }
    public decimal CostCr { get; set; }
    public List<TwinBomNodeDto> Children { get; set; } = new();
}

public class TwinComplianceCheckDto
{
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string State { get; set; } = "pass";
    public string? Tag { get; set; }
}

public class TwinRuleSummaryDto
{
    public int WarningsFound { get; set; }
    public int AutoFixed { get; set; }
    public int Open { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public class TwinActivityDto
{
    public DateTime At { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string? By { get; set; }
}

public class TwinMapPointDto
{
    public Guid? ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double CatchmentRadiusKm { get; set; }
    public bool IsHero { get; set; }
}

public class TwinSeasonPointDto
{
    public string Month { get; set; } = string.Empty;
    public decimal FeedFactor { get; set; } = 1m;
    public decimal YieldFactor { get; set; } = 1m;
    public decimal CbgKgDay { get; set; }
}

public class TwinDocumentDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string? Url { get; set; }
    public bool Available { get; set; }
}

public class TwinTourStepDto
{
    public int Order { get; set; }
    public string View { get; set; } = "pfd";
    public string? Tag { get; set; }
    public string Caption { get; set; } = string.Empty;
    public int DurationSeconds { get; set; } = 6;
}
