using System.Globalization;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Model.DTOs;
using ClosedXML.Excel;
using PidInstrumentType = BiogasApp.Database.Enums.PidInstrumentType;
using PidMedium = BiogasApp.Database.Enums.PidMedium;
using PidValveType = BiogasApp.Database.Enums.PidValveType;

namespace BiogasApp.Epc.Business.Drawing;

public static class InstrumentScheduleBuilder
{
    private static readonly string[] InstrumentHeaders =
    {
        "Sl No", "Tag No", "Type", "Service", "Location", "Range Min", "Range Max", "Unit", "Remarks"
    };

    private static readonly double[] InstrumentWidths = { 7, 14, 28, 30, 30, 12, 12, 10, 30 };

    private static readonly string[] ValveHeaders =
    {
        "Sl No", "Tag No", "Type", "Size (mm)", "Line No", "Medium", "Normal Position", "Remarks"
    };

    private static readonly double[] ValveWidths = { 7, 14, 18, 12, 18, 16, 16, 30 };

    public static byte[] Build(PidDiagram diagram, ProjectDto? project)
    {
        using var workbook = new XLWorkbook();

        var nodes = diagram.Nodes.ToDictionary(n => n.Id);
        var lines = diagram.Lines.ToDictionary(l => l.Id);

        var instrumentSheet = workbook.Worksheets.Add("Instrument Schedule");
        var row = WriteHeader(instrumentSheet, "INSTRUMENT SCHEDULE", project, diagram);
        WriteHeaderRow(instrumentSheet, row, InstrumentHeaders, InstrumentWidths);
        var top = row;
        row++;

        var serial = 1;
        foreach (var instrument in diagram.Instruments.OrderBy(i => i.TagNo, StringComparer.OrdinalIgnoreCase))
        {
            instrumentSheet.Cell(row, 1).Value = serial++;
            instrumentSheet.Cell(row, 2).Value = instrument.TagNo;
            instrumentSheet.Cell(row, 3).Value = InstrumentName((PidInstrumentType)instrument.InstrumentType);
            instrumentSheet.Cell(row, 4).Value = instrument.Service ?? string.Empty;
            instrumentSheet.Cell(row, 5).Value = LocationOf(instrument, nodes, lines);

            if (instrument.RangeMin.HasValue)
            {
                instrumentSheet.Cell(row, 6).Value = (double)instrument.RangeMin.Value;
            }

            if (instrument.RangeMax.HasValue)
            {
                instrumentSheet.Cell(row, 7).Value = (double)instrument.RangeMax.Value;
            }

            instrumentSheet.Cell(row, 8).Value = instrument.Unit ?? string.Empty;
            instrumentSheet.Cell(row, 9).Value = instrument.Notes ?? string.Empty;
            row++;
        }

        if (row > top + 1)
        {
            StyleTable(instrumentSheet.Range(top, 1, row - 1, InstrumentHeaders.Length));
        }

        var valveSheet = workbook.Worksheets.Add("Valve Schedule");
        row = WriteHeader(valveSheet, "VALVE SCHEDULE", project, diagram);
        WriteHeaderRow(valveSheet, row, ValveHeaders, ValveWidths);
        top = row;
        row++;

        serial = 1;
        foreach (var valve in diagram.Valves.OrderBy(v => v.TagNo, StringComparer.OrdinalIgnoreCase))
        {
            lines.TryGetValue(valve.PidLineId, out var line);

            valveSheet.Cell(row, 1).Value = serial++;
            valveSheet.Cell(row, 2).Value = valve.TagNo;
            valveSheet.Cell(row, 3).Value = ((PidValveType)valve.ValveType).ToString();
            valveSheet.Cell(row, 4).Value = Math.Round((double)valve.NominalSizeMm, 0);
            valveSheet.Cell(row, 5).Value = line?.LineNo ?? string.Empty;
            valveSheet.Cell(row, 6).Value = line is null ? string.Empty : ((PidMedium)line.Medium).ToString();
            valveSheet.Cell(row, 7).Value = valve.IsNormallyOpen ? "Normally open" : "Normally closed";
            valveSheet.Cell(row, 8).Value = valve.Notes ?? string.Empty;
            row++;
        }

        if (row > top + 1)
        {
            StyleTable(valveSheet.Range(top, 1, row - 1, ValveHeaders.Length));
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string LocationOf(
        PidInstrument instrument,
        Dictionary<long, PidNode> nodes,
        Dictionary<long, PidLine> lines)
    {
        if (instrument.PidNodeId.HasValue && nodes.TryGetValue(instrument.PidNodeId.Value, out var node))
        {
            return $"{node.TagNo} - {node.Name}";
        }

        if (instrument.PidLineId.HasValue && lines.TryGetValue(instrument.PidLineId.Value, out var line))
        {
            return $"Line {line.LineNo}";
        }

        return string.Empty;
    }

    private static string InstrumentName(PidInstrumentType type) => type switch
    {
        PidInstrumentType.PT => "Pressure transmitter",
        PidInstrumentType.TT => "Temperature transmitter",
        PidInstrumentType.FT => "Flow transmitter",
        PidInstrumentType.LT => "Level transmitter",
        PidInstrumentType.AT => "Analyzer (pH / DO / turbidity)",
        PidInstrumentType.LS => "Level switch",
        _ => type.ToString()
    };

    private static int WriteHeader(IXLWorksheet sheet, string title, ProjectDto? project, PidDiagram diagram)
    {
        sheet.Cell(1, 1).Value = title;
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;

        sheet.Cell(2, 1).Value = "Project";
        sheet.Cell(2, 2).Value = project?.Name ?? string.Empty;
        sheet.Cell(3, 1).Value = "Client";
        sheet.Cell(3, 2).Value = project?.ClientName ?? string.Empty;
        sheet.Cell(4, 1).Value = "P&ID";
        sheet.Cell(4, 2).Value = $"{diagram.DrawingNo} / R{diagram.RevisionNo}";
        sheet.Cell(5, 1).Value = "Date";
        sheet.Cell(5, 2).Value = DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);

        sheet.Range(2, 1, 5, 1).Style.Font.Bold = true;
        return 7;
    }

    private static void WriteHeaderRow(IXLWorksheet sheet, int row, string[] headers, double[] widths)
    {
        for (var c = 0; c < headers.Length; c++)
        {
            sheet.Cell(row, c + 1).Value = headers[c];
            sheet.Column(c + 1).Width = widths[c];
        }

        var range = sheet.Range(row, 1, row, headers.Length);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.LightGray;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void StyleTable(IXLRange range)
    {
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }
}
