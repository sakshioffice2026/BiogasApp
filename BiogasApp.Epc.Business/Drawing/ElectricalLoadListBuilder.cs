using System.Globalization;
using System.Text.RegularExpressions;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using ClosedXML.Excel;

namespace BiogasApp.Epc.Business.Drawing;

public static class ElectricalLoadListBuilder
{
    private const double SupplyVoltage = 415.0;
    private const double PowerFactor = 0.85;

    private static readonly double[] StandardKw =
    {
        0.37, 0.55, 0.75, 1.1, 1.5, 2.2, 3.7, 5.5, 7.5, 11, 15, 18.5, 22, 30, 37, 45, 55, 75, 90, 110, 132, 160
    };

    private static readonly string[] Headers =
    {
        "Sl No", "Tag No", "Description", "Unit Operation", "Connected Load (kW)",
        "Motor Rating (kW)", "Starter", "Supply"
    };

    private static readonly double[] Widths = { 7, 14, 50, 28, 20, 18, 22, 22 };

    public static byte[] Build(ProposalDto proposal, ProjectDto? project, double diversity = 0.80)
    {
        using var workbook = new XLWorkbook();

        var unitByTag = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in proposal.Equipment)
        {
            unitByTag[item.TagNo] = SplitPascal(((UnitOperationType)item.UnitType).ToString());
        }

        var loads = proposal.BoqLines
            .Where(b => string.Equals(b.Unit, "kW", StringComparison.OrdinalIgnoreCase)
                        && b.Quantity > 0
                        && (BoqCategory)b.Category != BoqCategory.Electrical
                        && !string.Equals(b.TagNo, "ELEC", StringComparison.OrdinalIgnoreCase))
            .OrderBy(b => b.TagNo ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sheet = workbook.Worksheets.Add("Load List");
        sheet.Cell(1, 1).Value = "ELECTRICAL LOAD LIST";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;
        sheet.Cell(2, 1).Value = "Project";
        sheet.Cell(2, 2).Value = project?.Name ?? string.Empty;
        sheet.Cell(3, 1).Value = "Client";
        sheet.Cell(3, 2).Value = project?.ClientName ?? string.Empty;
        sheet.Cell(4, 1).Value = "Calculation";
        sheet.Cell(4, 2).Value = $"{proposal.ProposalNo} (V{proposal.VersionNo})";
        sheet.Cell(5, 1).Value = "Date";
        sheet.Cell(5, 2).Value = DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
        sheet.Range(2, 1, 5, 1).Style.Font.Bold = true;

        var row = 7;
        for (var c = 0; c < Headers.Length; c++)
        {
            sheet.Cell(row, c + 1).Value = Headers[c];
            sheet.Column(c + 1).Width = Widths[c];
        }

        var header = sheet.Range(row, 1, row, Headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightGray;
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        var top = row;
        row++;

        double connected = 0;
        var serial = 1;

        foreach (var load in loads)
        {
            var kw = (double)load.Quantity;
            connected += kw;

            var tag = load.TagNo ?? string.Empty;
            unitByTag.TryGetValue(tag, out var unitName);

            sheet.Cell(row, 1).Value = serial++;
            sheet.Cell(row, 2).Value = tag;
            sheet.Cell(row, 3).Value = load.ItemDescription;
            sheet.Cell(row, 4).Value = unitName ?? string.Empty;
            sheet.Cell(row, 5).Value = Math.Round(kw, 2);
            sheet.Cell(row, 6).Value = NextStandardKw(kw);
            sheet.Cell(row, 7).Value = StarterFor(kw);
            sheet.Cell(row, 8).Value = $"{SupplyVoltage:0} V, 3-phase, 50 Hz";
            row++;
        }

        if (loads.Count > 0)
        {
            var table = sheet.Range(top, 1, row - 1, Headers.Length);
            table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            sheet.Cell(row, 3).Value = "Total connected load";
            sheet.Cell(row, 5).Value = Math.Round(connected, 2);
            sheet.Range(row, 1, row, Headers.Length).Style.Font.Bold = true;
        }
        else
        {
            sheet.Cell(row, 1).Value = "No motor loads found in the BoQ.";
        }

        var demand = connected * diversity;
        var demandKva = demand / PowerFactor;
        var incomerAmps = demand * 1000.0 / (Math.Sqrt(3.0) * SupplyVoltage * PowerFactor);

        var summary = workbook.Worksheets.Add("Summary");
        summary.Column(1).Width = 44;
        summary.Column(2).Width = 18;
        summary.Column(3).Width = 14;

        var rows = new List<(string Label, double Value, string Unit)>
        {
            ("Total connected load", Math.Round(connected, 2), "kW"),
            ("Diversity factor", diversity, string.Empty),
            ("Maximum demand", Math.Round(demand, 2), "kW"),
            ("Assumed power factor", PowerFactor, string.Empty),
            ("Maximum demand", Math.Round(demandKva, 2), "kVA"),
            ("Approx. incomer current at 415 V", Math.Round(incomerAmps, 1), "A")
        };

        summary.Cell(1, 1).Value = "Item";
        summary.Cell(1, 2).Value = "Value";
        summary.Cell(1, 3).Value = "Unit";
        var summaryHeader = summary.Range(1, 1, 1, 3);
        summaryHeader.Style.Font.Bold = true;
        summaryHeader.Style.Fill.BackgroundColor = XLColor.LightGray;

        var sr = 2;
        foreach (var (label, value, unit) in rows)
        {
            summary.Cell(sr, 1).Value = label;
            summary.Cell(sr, 2).Value = value;
            summary.Cell(sr, 3).Value = unit;
            sr++;
        }

        summary.Range(1, 1, sr - 1, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        summary.Range(1, 1, sr - 1, 3).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        summary.Cell(sr + 1, 1).Value = "Indicative values for proposal use. Verify with the electrical design.";
        summary.Cell(sr + 1, 1).Style.Font.Italic = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static double NextStandardKw(double kw)
    {
        foreach (var size in StandardKw)
        {
            if (size >= kw) return size;
        }

        return Math.Ceiling(kw);
    }

    private static string StarterFor(double kw) =>
        kw <= 7.5 ? "DOL" : kw <= 37 ? "Star-Delta" : "Soft starter / VFD";

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
