using System.Globalization;
using System.Text.RegularExpressions;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using ClosedXML.Excel;

namespace BiogasApp.Epc.Business.Drawing;

public static class HydraulicProfileBuilder
{
    public const double LinkLossM = 0.10;

    private static readonly string[] Headers =
    {
        "Sl No", "Tag No", "Unit Operation", "Flow (m3/h)", "Liquid Depth (m)", "Feed Mode",
        "Head Loss (m)", "HGL Inlet (m)", "HGL Outlet (m)", "Remarks"
    };

    private static readonly double[] Widths = { 7, 14, 28, 13, 15, 14, 13, 14, 14, 36 };

    private static readonly Dictionary<UnitOperationType, double> Loss = new()
    {
        [UnitOperationType.ScreenChamber] = 0.30,
        [UnitOperationType.OilGreaseTrap] = 0.15,
        [UnitOperationType.Equalization] = 0.10,
        [UnitOperationType.PhNeutralization] = 0.15,
        [UnitOperationType.CoagulationFlocculation] = 0.20,
        [UnitOperationType.DafApiSeparator] = 0.30,
        [UnitOperationType.PrimaryClarifier] = 0.40,
        [UnitOperationType.Aeration] = 0.30,
        [UnitOperationType.Mbbr] = 0.30,
        [UnitOperationType.AnaerobicReactor] = 0.50,
        [UnitOperationType.SecondaryClarifier] = 0.40,
        [UnitOperationType.PressureSandFilter] = 3.00,
        [UnitOperationType.ActivatedCarbonFilter] = 3.00,
        [UnitOperationType.UltraFiltration] = 15.00,
        [UnitOperationType.ReverseOsmosis] = 12.00,
        [UnitOperationType.Softener] = 2.50,
        [UnitOperationType.MultiEffectEvaporator] = 1.00,
        [UnitOperationType.AtfdCrystallizer] = 1.00,
        [UnitOperationType.Disinfection] = 0.30
    };

    private static readonly HashSet<UnitOperationType> Pumped = new()
    {
        UnitOperationType.Equalization,
        UnitOperationType.PressureSandFilter,
        UnitOperationType.ActivatedCarbonFilter,
        UnitOperationType.UltraFiltration,
        UnitOperationType.ReverseOsmosis,
        UnitOperationType.Softener,
        UnitOperationType.MultiEffectEvaporator,
        UnitOperationType.AtfdCrystallizer
    };

    public static byte[] Build(ProposalDto proposal, ProjectDto? project, double dischargeLevelM = 100.0)
    {
        using var workbook = new XLWorkbook();

        var units = proposal.Equipment
            .GroupBy(e => e.SequenceNo)
            .OrderBy(g => g.Key)
            .Select(g => g.OrderBy(x => x.TagNo, StringComparer.OrdinalIgnoreCase).ToList())
            .Where(items => IsProcessUnit((UnitOperationType)items[0].UnitType))
            .ToList();

        var sheet = workbook.Worksheets.Add("Hydraulic Profile");
        sheet.Cell(1, 1).Value = "HYDRAULIC PROFILE (INDICATIVE)";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;
        sheet.Cell(2, 1).Value = "Project";
        sheet.Cell(2, 2).Value = project?.Name ?? string.Empty;
        sheet.Cell(3, 1).Value = "Client";
        sheet.Cell(3, 2).Value = project?.ClientName ?? string.Empty;
        sheet.Cell(4, 1).Value = "Calculation";
        sheet.Cell(4, 2).Value = $"{proposal.ProposalNo} (V{proposal.VersionNo})";
        sheet.Cell(5, 1).Value = "Final outlet level (m)";
        sheet.Cell(5, 2).Value = dischargeLevelM;
        sheet.Cell(6, 1).Value = "Date";
        sheet.Cell(6, 2).Value = DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
        sheet.Range(2, 1, 6, 1).Style.Font.Bold = true;

        var row = 8;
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

        var count = units.Count;
        var inlet = new double[count];
        var outlet = new double[count];
        var level = dischargeLevelM;

        for (var i = count - 1; i >= 0; i--)
        {
            var type = (UnitOperationType)units[i][0].UnitType;
            outlet[i] = level;
            inlet[i] = outlet[i] + LossOf(type);
            level = inlet[i] + LinkLossM;
        }

        for (var i = 0; i < count; i++)
        {
            var items = units[i];
            var first = items[0];
            var type = (UnitOperationType)first.UnitType;
            var p = first.Parameters ?? new Dictionary<string, decimal>();
            var pumped = Pumped.Contains(type);

            sheet.Cell(row, 1).Value = i + 1;
            sheet.Cell(row, 2).Value = first.TagNo;
            sheet.Cell(row, 3).Value = SplitPascal(type.ToString());

            var flow = FlowPerHour(items);
            if (flow.HasValue)
            {
                sheet.Cell(row, 4).Value = Math.Round(flow.Value, 2);
            }

            if (p.TryGetValue("DepthM", out var depth))
            {
                sheet.Cell(row, 5).Value = Math.Round((double)depth, 2);
            }

            sheet.Cell(row, 6).Value = pumped ? "Pumped" : "Gravity";
            sheet.Cell(row, 7).Value = LossOf(type);
            sheet.Cell(row, 8).Value = Math.Round(inlet[i], 2);
            sheet.Cell(row, 9).Value = Math.Round(outlet[i], 2);
            sheet.Cell(row, 10).Value = pumped ? "Feed pump / residual pressure head" : string.Empty;
            row++;
        }

        if (count > 0)
        {
            var table = sheet.Range(top, 1, row - 1, Headers.Length);
            table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            sheet.Cell(row + 1, 1).Value = "Total head from first inlet to final outlet (m)";
            sheet.Cell(row + 1, 1).Style.Font.Bold = true;
            sheet.Cell(row + 1, 8).Value = Math.Round(inlet[0] - outlet[count - 1], 2);
        }
        else
        {
            sheet.Cell(row, 1).Value = "No process units found in the calculation.";
        }

        sheet.Cell(row + 3, 1).Value = "Indicative allowances only. Replace with site-specific levels after survey.";
        sheet.Cell(row + 3, 1).Style.Font.Italic = true;

        var basis = workbook.Worksheets.Add("Basis");
        basis.Cell(1, 1).Value = "Unit Operation";
        basis.Cell(1, 2).Value = "Assumed Head Loss (m)";
        basis.Cell(1, 3).Value = "Feed Mode";
        basis.Column(1).Width = 30;
        basis.Column(2).Width = 22;
        basis.Column(3).Width = 14;

        var basisHeader = basis.Range(1, 1, 1, 3);
        basisHeader.Style.Font.Bold = true;
        basisHeader.Style.Fill.BackgroundColor = XLColor.LightGray;

        var br = 2;
        foreach (var kv in Loss.OrderBy(x => x.Key.ToString(), StringComparer.OrdinalIgnoreCase))
        {
            basis.Cell(br, 1).Value = SplitPascal(kv.Key.ToString());
            basis.Cell(br, 2).Value = kv.Value;
            basis.Cell(br, 3).Value = Pumped.Contains(kv.Key) ? "Pumped" : "Gravity";
            br++;
        }

        basis.Cell(br + 1, 1).Value = "Interconnecting pipe / channel allowance (m per link)";
        basis.Cell(br + 1, 2).Value = LinkLossM;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static bool IsProcessUnit(UnitOperationType type) =>
        type is not (UnitOperationType.ChemicalDosing
            or UnitOperationType.SludgeThickener
            or UnitOperationType.FilterPress);

    private static double LossOf(UnitOperationType type) =>
        Loss.TryGetValue(type, out var value) ? value : 0.30;

    private static double? FlowPerHour(List<EquipmentDto> items)
    {
        foreach (var item in items)
        {
            var p = item.Parameters;
            if (p is null) continue;

            if (p.TryGetValue("FlowM3PerHour", out var perHour)) return (double)perHour;
            if (p.TryGetValue("FlowM3PerDay", out var perDay)) return (double)perDay / 24.0;
            if (p.TryGetValue("FeedM3PerDay", out var feed)) return (double)feed / 24.0;
        }

        return null;
    }

    private static string SplitPascal(string value) =>
        Regex.Replace(value, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
