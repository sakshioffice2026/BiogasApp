namespace BiogasApp.Epc.Model.DTOs;

public class StreamInputDto
{
    public long Id { get; set; }

    public long EnquiryId { get; set; }

    public long? ProjectId { get; set; }

    public string StreamName { get; set; } = string.Empty;

    public decimal FlowM3PerDay { get; set; }

    public decimal CodMgL { get; set; }

    public decimal BodMgL { get; set; }

    public decimal TssMgL { get; set; }

    public decimal TdsMgL { get; set; }

    public decimal OilGreaseMgL { get; set; }

    public decimal Ph { get; set; } = 7.00m;

    public decimal TemperatureC { get; set; } = 30.00m;
}