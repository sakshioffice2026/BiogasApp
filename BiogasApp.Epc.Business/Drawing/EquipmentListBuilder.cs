using System.Globalization;
using System.Text.RegularExpressions;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using ClosedXML.Excel;

namespace BiogasApp.Epc.Business.Drawing;

public static class EquipmentListBuilder
{
    private static readonly string[] Headers =
    {
        "Sl No", "Tag No", "Unit Operation", "Description", "Material", "Size (m)", "Volume (m3)", "Flow (m3/day)"
    };

    private static readonly double[] Widths = { 7, 14, 28, 46, 20, 24, 14, 16 };

    public static byte[] Build(ProposalDto proposal, ProjectDto? project)
    {
        using var workbook = new XLWorkbook();

        var items = proposal.Equipment
            .OrderBy(e => e.SequenceNo)
            .ThenBy(e => e.TagNo, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sheet = workbook.Worksheets.Add("Equipment List");
        var row = WriteHeader(sheet, "EQUIPMENT LIST", project, proposal);

        for (var c = 0; c < Headers.Length; c++)
        {
            sheet.Cell(row, c + 1).Value = Headers[c];
            sheet.Column(c + 1).Width = Widths[c];
        }

        StyleHeaderRow(sheet.Range(row, 1, row, Headers.Length));
        var tableTop = row;
        row++;

        var serial = 1;
        foreach (var item in items)
        {
            var p = item.Parameters ?? new Dictionary<string, decimal>();

            sheet.Cell(row, 1).Value = serial++;
            sheet.Cell(row, 2).Value = item.TagNo;
            sheet.Cell(row, 3).Value = SplitPascal(((UnitOperationType)item.UnitType).ToString());
            sheet.Cell(row, 4).Value = item.Description;
            sheet.Cell(row, 5).Value = item.MaterialName;
            sheet.Cell(row, 6).Value = SizeText(p);

            if (p.TryGetValue("VolumeM3", out var volume))
            {
                sheet.Cell(row, 7).Value = Math.Round((double)volume, 2);
            }

            var flow = FlowPerDay(p);
            if (flow.HasValue)
            {
                sheet.Cell(row, 8).Value = Math.Round(flow.Value, 1);
            }

            row++;
        }

        if (items.Count > 0)
        {
            StyleTable(sheet.Range(tableTop, 1, row - 1, Headers.Length));
        }

        sheet.Cell(row + 1, 1).Value = "Indicative sizing for proposal use. Verify before procurement.";
        sheet.Cell(row + 1, 1).Style.Font.Italic = true;

        var parameters = workbook.Worksheets.Add("Parameters");
        parameters.Cell(1, 1).Value = "Tag No";
        parameters.Cell(1, 2).Value = "Parameter";
        parameters.Cell(1, 3).Value = "Value";
        parameters.Column(1).Width = 14;
        parameters.Column(2).Width = 36;
        parameters.Column(3).Width = 16;
        StyleHeaderRow(parameters.Range(1, 1, 1, 3));

        var pr = 2;
        foreach (var item in items)
        {
            foreach (var kv in (item.Parameters ?? new Dictionary<string, decimal>()).OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                parameters.Cell(pr, 1).Value = item.TagNo;
                parameters.Cell(pr, 2).Value = SplitPascal(kv.Key);
                parameters.Cell(pr, 3).Value = (double)kv.Value;
                pr++;
            }
        }

        if (pr > 2)
        {
            StyleTable(parameters.Range(1, 1, pr - 1, 3));
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static int WriteHeader(IXLWorksheet sheet, string title, ProjectDto? project, ProposalDto proposal)
    {
        sheet.Cell(1, 1).Value = title;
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
        return 7;
    }

    private static void StyleHeaderRow(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.LightGray;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void StyleTable(IXLRange range)
    {
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private static string SizeText(Dictionary<string, decimal> p)
    {
        string Fmt(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        string text;
        if (p.TryGetValue("LengthM", out var length) && p.TryGetValue("WidthM", out var width))
        {
            text = $"{Fmt(length)} x {Fmt(width)}";
        }
        else if (p.TryGetValue("DiameterM", out var diameter))
        {
            text = $"Dia {Fmt(diameter)}";
        }
        else
        {
            return string.Empty;
        }

        if (p.TryGetValue("DepthM", out var depth))
        {
            text += $" x {Fmt(depth)}";
        }

        return text;
    }

    private static double? FlowPerDay(Dictionary<string, decimal> p)
    {
        if (p.TryGetValue("FlowM3PerDay", out var perDay)) return (double)perDay;
        if (p.TryGetValue("FeedM3PerDay", out var feed)) return (double)feed;
        if (p.TryGetValue("FlowM3PerHour", out var perHour)) return (double)perHour * 24.0;
        return null;
    }

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
