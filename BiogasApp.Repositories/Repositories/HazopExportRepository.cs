using System.Globalization;
using System.Text;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using ClosedXML.Excel;

namespace BiogasApp.Repositories.Repositories;

public class HazopExportRepository : IHazopExport
{
    private const string Disclaimer = "Draft for review by a qualified safety engineer. Not a compliance statement.";
    private const int HeaderRow = 8;
    private const int WrapChars = 52;

    private readonly IHazopRepository _hazop;

    public HazopExportRepository(IHazopRepository hazop)
    {
        _hazop = hazop;
    }

    // ------------------------------------------------------------------ Excel

    public async Task<byte[]?> BuildExcelAsync(Guid studyId, CancellationToken cancellationToken = default)
    {
        var study = await _hazop.GetStudyAsync(studyId, cancellationToken);
        if (study == null)
        {
            return null;
        }

        using var wb = new XLWorkbook();

        BuildSummarySheet(wb.AddWorksheet("Summary"), study);
        BuildWorksheetSheet(wb.AddWorksheet("HAZOP Worksheet"), study);
        BuildActionsSheet(wb.AddWorksheet("Actions"), study);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildSummarySheet(IXLWorksheet ws, HazopStudyDto s)
    {
        WriteHeaderBlock(ws, s, "HAZOP STUDY SUMMARY");

        var all = s.Nodes.SelectMany(n => n.Deviations).ToList();

        var rows = new (string Label, int Value)[]
        {
            ("Nodes", s.Summary.NodeCount),
            ("Deviations", s.Summary.DeviationCount),
            ("High risk", all.Count(d => d.RiskLevel == RiskLevel.High)),
            ("Medium risk", all.Count(d => d.RiskLevel == RiskLevel.Medium)),
            ("Low risk", all.Count(d => d.RiskLevel == RiskLevel.Low)),
            ("Missing safeguards", s.Summary.MissingSafeguardCount),
            ("Open actions", s.Summary.OpenActionCount)
        };

        var r = HeaderRow;
        SetText(ws, r, 1, "Measure");
        SetText(ws, r, 2, "Count");
        StyleHeader(ws, r, 2);
        r++;

        foreach (var row in rows)
        {
            SetText(ws, r, 1, row.Label);
            ws.Cell(r, 2).Value = row.Value;
            r++;
        }

        Finish(ws, 2, r - 1);
        ws.Column(1).Width = 26;
        ws.Column(2).Width = 12;
    }

    private static void BuildWorksheetSheet(IXLWorksheet ws, HazopStudyDto s)
    {
        WriteHeaderBlock(ws, s, "HAZOP WORKSHEET");

        var headers = new[]
        {
            "Node", "Tag", "Guide word", "Parameter", "Deviation", "Causes", "Consequences",
            "Existing safeguards", "Missing safeguard", "S", "L", "Risk", "Level", "Recommended action"
        };
        WriteTableHeader(ws, headers);

        var r = HeaderRow + 1;
        foreach (var n in s.Nodes.OrderBy(x => x.NodeNo))
        {
            foreach (var d in n.Deviations)
            {
                SetText(ws, r, 1, n.NodeNo.ToString(CultureInfo.InvariantCulture));
                SetText(ws, r, 2, n.Tag);
                SetText(ws, r, 3, GuideText(d.GuideWord));
                SetText(ws, r, 4, d.Parameter.ToString());
                SetText(ws, r, 5, d.Deviation);
                SetText(ws, r, 6, d.Causes);
                SetText(ws, r, 7, d.Consequences);
                SetText(ws, r, 8, d.Safeguards);
                SetText(ws, r, 9, d.HasMissingSafeguard ? (d.MissingSafeguardNote ?? "Yes") : string.Empty);
                ws.Cell(r, 10).Value = d.Severity;
                ws.Cell(r, 11).Value = d.Likelihood;
                ws.Cell(r, 12).Value = d.RiskScore;
                SetText(ws, r, 13, d.RiskLevel.ToString());
                SetText(ws, r, 14, d.RecommendedAction);

                ws.Cell(r, 13).Style.Fill.BackgroundColor = LevelColor(d.RiskLevel);
                r++;
            }
        }

        Finish(ws, headers.Length, r - 1);

        var widths = new double[] { 7, 12, 12, 12, 24, 32, 32, 32, 28, 5, 5, 7, 9, 34 };
        for (var c = 0; c < widths.Length; c++)
        {
            ws.Column(c + 1).Width = widths[c];
        }

        if (r - 1 >= HeaderRow + 1)
        {
            var body = ws.Range(HeaderRow + 1, 1, r - 1, headers.Length);
            body.Style.Alignment.WrapText = true;
            body.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        }
    }

    private static void BuildActionsSheet(IXLWorksheet ws, HazopStudyDto s)
    {
        WriteHeaderBlock(ws, s, "HAZOP ACTION REGISTER");

        var headers = new[]
        {
            "Node", "Tag", "Deviation", "Action no", "Action", "Owner", "Due date", "Status",
            "Closed by", "Closed at", "Closure remarks"
        };
        WriteTableHeader(ws, headers);

        var r = HeaderRow + 1;
        foreach (var n in s.Nodes.OrderBy(x => x.NodeNo))
        {
            foreach (var d in n.Deviations)
            {
                foreach (var a in d.Actions.OrderBy(x => x.ActionNo))
                {
                    SetText(ws, r, 1, n.NodeNo.ToString(CultureInfo.InvariantCulture));
                    SetText(ws, r, 2, n.Tag);
                    SetText(ws, r, 3, $"{GuideText(d.GuideWord)} {d.Parameter} - {d.Deviation}");
                    ws.Cell(r, 4).Value = a.ActionNo;
                    SetText(ws, r, 5, a.Description);
                    SetText(ws, r, 6, a.Owner);
                    SetDate(ws, r, 7, a.DueDate);
                    SetText(ws, r, 8, a.Status.ToString());
                    SetText(ws, r, 9, a.ClosedBy);
                    SetDate(ws, r, 10, a.ClosedAt);
                    SetText(ws, r, 11, a.ClosureRemarks);
                    r++;
                }
            }
        }

        Finish(ws, headers.Length, r - 1);

        var widths = new double[] { 7, 12, 34, 10, 40, 18, 14, 12, 16, 14, 30 };
        for (var c = 0; c < widths.Length; c++)
        {
            ws.Column(c + 1).Width = widths[c];
        }

        if (r - 1 >= HeaderRow + 1)
        {
            var body = ws.Range(HeaderRow + 1, 1, r - 1, headers.Length);
            body.Style.Alignment.WrapText = true;
            body.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        }
    }

    private static void WriteHeaderBlock(IXLWorksheet ws, HazopStudyDto s, string title)
    {
        SetText(ws, 1, 1, title);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        SetText(ws, 2, 1, "Project");
        SetText(ws, 2, 2, s.ProjectName);
        SetText(ws, 3, 1, "Drawing No");
        SetText(ws, 3, 2, s.DrawingNo);
        SetText(ws, 4, 1, "P&ID revision");
        SetText(ws, 4, 2, $"Rev {s.PidRevisionNo}");
        SetText(ws, 5, 1, "HAZOP revision / status");
        SetText(ws, 5, 2, $"Rev {s.StudyRevisionNo} / {s.Status}");
        SetText(ws, 6, 1, Disclaimer);

        ws.Range(2, 1, 5, 1).Style.Font.Bold = true;
        ws.Cell(6, 1).Style.Font.Italic = true;
        ws.Cell(6, 1).Style.Font.FontColor = XLColor.DarkRed;
    }

    private static void WriteTableHeader(IXLWorksheet ws, string[] headers)
    {
        for (var c = 0; c < headers.Length; c++)
        {
            SetText(ws, HeaderRow, c + 1, headers[c]);
        }

        StyleHeader(ws, HeaderRow, headers.Length);
    }

    private static void StyleHeader(IXLWorksheet ws, int row, int columnCount)
    {
        var range = ws.Range(row, 1, row, columnCount);
        range.Style.Font.Bold = true;
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
    }

    private static void Finish(IXLWorksheet ws, int columnCount, int lastRow)
    {
        if (lastRow >= HeaderRow)
        {
            var table = ws.Range(HeaderRow, 1, lastRow, columnCount);
            table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        ws.SheetView.FreezeRows(HeaderRow);
    }

    private static XLColor LevelColor(RiskLevel level) => level switch
    {
        RiskLevel.High => XLColor.FromHtml("#F4B6B6"),
        RiskLevel.Medium => XLColor.FromHtml("#FFE699"),
        _ => XLColor.FromHtml("#C6E0B4")
    };

    private static void SetText(IXLWorksheet ws, int row, int col, string? value)
    {
        ws.Cell(row, col).Value = value ?? string.Empty;
    }

    private static void SetDate(IXLWorksheet ws, int row, int col, DateTime? value)
    {
        if (!value.HasValue)
        {
            return;
        }

        ws.Cell(row, col).Value = value.Value;
        ws.Cell(row, col).Style.DateFormat.Format = "dd-MMM-yyyy";
    }

    // ------------------------------------------------------------------ PDF

    public async Task<byte[]?> BuildPdfAsync(Guid studyId, CancellationToken cancellationToken = default)
    {
        var s = await _hazop.GetStudyAsync(studyId, cancellationToken);
        if (s == null)
        {
            return null;
        }

        var pdf = new DatasheetPdfWriter.Pdf(
            Ascii($"BiogasApp - HAZOP Study - {s.DrawingNo} Rev {s.PidRevisionNo} - HAZOP Rev {s.StudyRevisionNo}"));

        pdf.Banner("HAZOP STUDY", Ascii(s.Title));

        var info = new List<(string, string)>
        {
            ("Project", Ascii(s.ProjectName)),
            ("Drawing No", Ascii(s.DrawingNo)),
            ("P&ID revision", $"Rev {s.PidRevisionNo}"),
            ("HAZOP revision / status", $"Rev {s.StudyRevisionNo} / {s.Status}"),
            ("Created by", Dash(Ascii(s.CreatedBy))),
            ("Approved by", Dash(Ascii(s.ApprovedBy)))
        };
        pdf.InfoRows(info);

        var summary = new List<(string, string)>();
        AddWrapped(summary, "Note", Disclaimer);
        summary.Add(("Nodes", s.Summary.NodeCount.ToString(CultureInfo.InvariantCulture)));
        summary.Add(("Deviations", s.Summary.DeviationCount.ToString(CultureInfo.InvariantCulture)));
        summary.Add(("High risk", s.Summary.HighRiskCount.ToString(CultureInfo.InvariantCulture)));
        summary.Add(("Missing safeguards", s.Summary.MissingSafeguardCount.ToString(CultureInfo.InvariantCulture)));
        summary.Add(("Open actions", s.Summary.OpenActionCount.ToString(CultureInfo.InvariantCulture)));

        pdf.Section("Summary");
        pdf.KeyValueRows(summary);

        foreach (var n in s.Nodes.OrderBy(x => x.NodeNo))
        {
            pdf.Section(Ascii($"Node {n.NodeNo} - {n.Tag} {n.Name}"));

            var nodeRows = new List<(string, string)>();
            AddWrapped(nodeRows, "Equipment type", n.EquipmentType, false);
            AddWrapped(nodeRows, "Design intent", n.DesignIntent, false);
            AddWrapped(nodeRows, "Design conditions", n.DesignConditions, false);
            AddWrapped(nodeRows, "Lines", n.LineNos, false);
            if (nodeRows.Count > 0)
            {
                pdf.KeyValueRows(nodeRows);
            }

            foreach (var d in n.Deviations)
            {
                var rows = new List<(string, string)>();
                AddWrapped(rows, "Deviation", $"{GuideText(d.GuideWord)} {d.Parameter} - {d.Deviation}");
                AddWrapped(rows, "Causes", d.Causes);
                AddWrapped(rows, "Consequences", d.Consequences);
                AddWrapped(rows, "Existing safeguards", d.Safeguards);

                if (d.HasMissingSafeguard)
                {
                    AddWrapped(rows, "Missing safeguard", d.MissingSafeguardNote ?? "Yes");
                }

                rows.Add(("Risk", $"S{d.Severity} x L{d.Likelihood} = {d.RiskScore} ({d.RiskLevel})"));
                AddWrapped(rows, "Recommended action", d.RecommendedAction);

                foreach (var a in d.Actions.OrderBy(x => x.ActionNo))
                {
                    AddWrapped(rows, $"Action {a.ActionNo}",
                        $"{a.Description} ({Dash(a.Owner)}, due {Date(a.DueDate)}, {a.Status})");
                }

                pdf.KeyValueRows(rows);
            }
        }

        var actionRows = new List<string[]>();
        foreach (var n in s.Nodes.OrderBy(x => x.NodeNo))
        {
            foreach (var d in n.Deviations)
            {
                foreach (var a in d.Actions.OrderBy(x => x.ActionNo))
                {
                    actionRows.Add(new[]
                    {
                        $"{n.NodeNo}.{a.ActionNo}",
                        Ascii(a.Description),
                        Ascii(Dash(a.Owner)),
                        Date(a.DueDate),
                        a.Status.ToString()
                    });
                }
            }
        }

        if (actionRows.Count > 0)
        {
            pdf.Section("Action register");
            pdf.Table(
                new[] { "No", "Action", "Owner", "Due", "Status" },
                new double[] { 40, 230, 100, 75, 70 },
                actionRows);
        }

        return pdf.Build();
    }

    // ------------------------------------------------------------------ helpers

    private static string GuideText(GuideWord g) => g == GuideWord.OtherThan ? "Other than" : g.ToString();

    private static string Date(DateTime? value) =>
        value.HasValue ? value.Value.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) : "-";

    private static string Dash(string? value) => string.IsNullOrWhiteSpace(value) ? "-" : value;

    private static void AddWrapped(List<(string, string)> rows, string label, string? text, bool showDashWhenEmpty = true)
    {
        var clean = Ascii(text);
        if (string.IsNullOrWhiteSpace(clean))
        {
            if (showDashWhenEmpty)
            {
                rows.Add((label, "-"));
            }

            return;
        }

        var first = true;
        foreach (var line in Wrap(clean, WrapChars))
        {
            rows.Add((first ? label : string.Empty, line));
            first = false;
        }
    }

    private static IEnumerable<string> Wrap(string text, int width)
    {
        var words = text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var line = new StringBuilder();

        foreach (var w in words)
        {
            var word = w;

            while (word.Length > width)
            {
                if (line.Length > 0)
                {
                    yield return line.ToString();
                    line.Clear();
                }

                yield return word[..width];
                word = word[width..];
            }

            if (word.Length == 0)
            {
                continue;
            }

            if (line.Length > 0 && line.Length + 1 + word.Length > width)
            {
                yield return line.ToString();
                line.Clear();
            }

            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(word);
        }

        if (line.Length > 0)
        {
            yield return line.ToString();
        }
    }

    private static string Ascii(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (ch >= 32 && ch <= 126)
            {
                sb.Append(ch);
            }
            else if (ch == '\r' || ch == '\n' || ch == '\t')
            {
                sb.Append(' ');
            }
            else
            {
                sb.Append('-');
            }
        }

        return sb.ToString();
    }
}