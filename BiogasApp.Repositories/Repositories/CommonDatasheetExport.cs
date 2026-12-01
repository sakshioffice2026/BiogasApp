using System.Globalization;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;
using ClosedXML.Excel;

namespace BiogasApp.Repositories.Repositories;

public class CommonDatasheetExport : ICommonDatasheetExport
{
    private static readonly DatasheetFieldGroup[] Groups =
    {
        DatasheetFieldGroup.Process,
        DatasheetFieldGroup.Mechanical,
        DatasheetFieldGroup.Utilities,
        DatasheetFieldGroup.Notes
    };

    private readonly IDatasheetService _service;

    public CommonDatasheetExport(IDatasheetService service)
    {
        _service = service;
    }

    // ------------------------------------------------------------------ Excel

    public async Task<byte[]> BuildExcelAsync(
        DatasheetSourceSystem system,
        string projectId,
        string? equipmentId,
        CancellationToken cancellationToken = default)
    {
        var sheets = await LoadAsync(system, projectId, equipmentId, cancellationToken);

        using var wb = new XLWorkbook();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Index" };

        var index = wb.Worksheets.Add("Index");
        index.Cell(1, 1).Value = "Equipment datasheet index";
        index.Cell(1, 1).Style.Font.Bold = true;
        index.Cell(2, 1).Value = $"{sheets[0].ProjectName} ({system})";

        var headers = new[] { "Tag", "Name", "Type", "Qty", "Revision", "Status" };
        for (var c = 0; c < headers.Length; c++)
        {
            index.Cell(4, c + 1).Value = headers[c];
            index.Cell(4, c + 1).Style.Font.Bold = true;
        }

        var row = 5;
        foreach (var d in sheets)
        {
            index.Cell(row, 1).Value = d.Tag;
            index.Cell(row, 2).Value = d.Name;
            index.Cell(row, 3).Value = d.EquipmentType;
            index.Cell(row, 4).Value = d.Quantity;
            index.Cell(row, 5).Value = d.CurrentRevisionNo;
            index.Cell(row, 6).Value = d.Status.ToString();
            row++;
        }
        index.Columns().AdjustToContents();

        foreach (var d in sheets)
        {
            var ws = wb.Worksheets.Add(UniqueSheetName(d.Tag, used));
            var r = 1;

            ws.Cell(r, 1).Value = $"{d.Tag} - {d.Name}";
            ws.Cell(r, 1).Style.Font.Bold = true;
            r += 2;

            foreach (var (label, value) in InfoRows(d))
            {
                ws.Cell(r, 1).Value = label;
                ws.Cell(r, 2).Value = value;
                r++;
            }
            r++;

            foreach (var group in Groups)
            {
                var fields = d.Fields.Where(f => f.Group == group).OrderBy(f => f.SortOrder).ToList();
                if (fields.Count == 0) continue;

                ws.Cell(r, 1).Value = group.ToString();
                ws.Cell(r, 1).Style.Font.Bold = true;
                r++;

                foreach (var f in fields)
                {
                    ws.Cell(r, 1).Value = f.Label;
                    ws.Cell(r, 2).Value = f.Value ?? string.Empty;
                    ws.Cell(r, 3).Value = f.Unit ?? string.Empty;
                    ws.Cell(r, 4).Value = f.Source.ToString();
                    ws.Cell(r, 5).Value = f.BasisRef ?? string.Empty;
                    r++;
                }
                r++;
            }

            if (d.Vendor is not null)
            {
                ws.Cell(r, 1).Value = "Vendor data";
                ws.Cell(r, 1).Style.Font.Bold = true;
                r++;
                foreach (var (label, value) in VendorRows(d.Vendor))
                {
                    ws.Cell(r, 1).Value = label;
                    ws.Cell(r, 2).Value = value;
                    r++;
                }
                r++;
            }

            if (d.Revisions.Count > 0)
            {
                ws.Cell(r, 1).Value = "Revision history";
                ws.Cell(r, 1).Style.Font.Bold = true;
                r++;
                foreach (var rev in d.Revisions)
                {
                    ws.Cell(r, 1).Value = $"Rev {rev.RevisionNo}";
                    ws.Cell(r, 2).Value = rev.Status.ToString();
                    ws.Cell(r, 3).Value = rev.CreatedBy ?? string.Empty;
                    ws.Cell(r, 4).Value = rev.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    ws.Cell(r, 5).Value = rev.Remarks ?? string.Empty;
                    r++;
                }
            }

            ws.Columns().AdjustToContents();
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ PDF

    public async Task<byte[]> BuildPdfAsync(
        DatasheetSourceSystem system,
        string projectId,
        string? equipmentId,
        CancellationToken cancellationToken = default)
    {
        var sheets = await LoadAsync(system, projectId, equipmentId, cancellationToken);
        var pdf = new DatasheetPdfWriter.Pdf($"BiogasApp - Equipment Datasheet - {sheets[0].ProjectName}");

        if (sheets.Count > 1)
        {
            pdf.Banner("EQUIPMENT DATASHEET INDEX", $"{sheets[0].ProjectName} ({system})");
            var rows = sheets.Select(d => new[]
            {
                d.Tag, d.Name, d.EquipmentType, $"Rev {d.CurrentRevisionNo}", d.Status.ToString()
            }).ToList();
            pdf.Table(new[] { "Tag", "Name", "Type", "Rev", "Status" }, new double[] { 70, 150, 150, 40, 105 }, rows);
        }

        var first = sheets.Count == 1;
        foreach (var d in sheets)
        {
            if (!first)
            {
                pdf.NewPage();
            }
            first = false;

            pdf.Banner($"{d.Tag} - {d.Name}", $"{d.ProjectName} | {d.EquipmentType}");
            pdf.InfoRows(InfoRows(d));

            foreach (var group in Groups)
            {
                var fields = d.Fields.Where(f => f.Group == group).OrderBy(f => f.SortOrder).ToList();
                if (fields.Count == 0) continue;

                pdf.Section(group.ToString());
                pdf.KeyValueRows(fields.Select(f => (f.Label, Show(f.Value, f.Unit))));
            }

            if (d.Vendor is not null)
            {
                pdf.Section("Vendor data");
                pdf.KeyValueRows(VendorRows(d.Vendor));
            }

            if (d.Revisions.Count > 0)
            {
                pdf.Section("Revision history");
                var rows = d.Revisions.Select(rev => new[]
                {
                    $"Rev {rev.RevisionNo}",
                    rev.Status.ToString(),
                    rev.CreatedBy ?? "-",
                    rev.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    rev.Remarks ?? "-"
                }).ToList();
                pdf.Table(new[] { "Revision", "Status", "By", "Date", "Remarks" }, new double[] { 55, 75, 115, 100, 170 }, rows);
            }
        }

        return pdf.Build();
    }

    // ------------------------------------------------------------------ helpers

    private async Task<List<CommonDatasheetDto>> LoadAsync(
        DatasheetSourceSystem system,
        string projectId,
        string? equipmentId,
        CancellationToken cancellationToken)
    {
        var result = new List<CommonDatasheetDto>();

        if (!string.IsNullOrWhiteSpace(equipmentId))
        {
            var one = await _service.GetDatasheetAsync(system, projectId, equipmentId, cancellationToken);
            if (one is not null) result.Add(one);
        }
        else
        {
            var workspace = await _service.GetWorkspaceAsync(system, projectId, cancellationToken);
            if (workspace is not null)
            {
                foreach (var item in workspace.Items.OrderBy(i => i.Tag, StringComparer.OrdinalIgnoreCase))
                {
                    var d = await _service.GetDatasheetAsync(system, projectId, item.SourceEquipmentId, cancellationToken);
                    if (d is not null) result.Add(d);
                }
            }
        }

        if (result.Count == 0)
        {
            throw new InvalidOperationException("No equipment found for this datasheet.");
        }

        return result;
    }

    private static List<(string Label, string Value)> InfoRows(CommonDatasheetDto d)
    {
        var approved = d.Status == DatasheetStatus.Approved;
        return new List<(string, string)>
        {
            ("Project", d.ProjectName),
            ("Source system", d.SourceSystem.ToString()),
            ("Tag", d.Tag),
            ("Equipment type", d.EquipmentType),
            ("Revision / Status", $"Rev {d.CurrentRevisionNo} / {d.Status}"),
            ("Document status", approved ? "Approved" : "Preliminary - not approved")
        };
    }

    private static List<(string Label, string Value)> VendorRows(CommonDatasheetVendorDto v) => new()
    {
        ("Vendor", Show(v.VendorName, null)),
        ("Quote reference", Show(v.QuoteRef, null)),
        ("Make", Show(v.Make, null)),
        ("Model", Show(v.Model, null)),
        ("Material", Show(v.Material, null)),
        ("Weight", Show(Dec(v.WeightKg), "kg")),
        ("Price", Show(Dec(v.Price), v.Currency)),
        ("Delivery", Show(v.DeliveryWeeks?.ToString(CultureInfo.InvariantCulture), "weeks")),
        ("Remarks", Show(v.Remarks, null))
    };

    private static string Show(string? value, string? unit)
    {
        if (string.IsNullOrWhiteSpace(value)) return "-";
        return string.IsNullOrWhiteSpace(unit) ? value : $"{value} {unit}";
    }

    private static string? Dec(decimal? value)
        => value?.ToString("0.###", CultureInfo.InvariantCulture);

    private static string UniqueSheetName(string tag, HashSet<string> used)
    {
        var name = new string((string.IsNullOrWhiteSpace(tag) ? "Sheet" : tag)
            .Select(c => "[]:*?/\\".IndexOf(c) >= 0 ? '_' : c).ToArray());
        if (name.Length > 31) name = name.Substring(0, 31);

        var candidate = name;
        var n = 2;
        while (!used.Add(candidate))
        {
            var suffix = "_" + n++;
            candidate = (name.Length + suffix.Length > 31 ? name.Substring(0, 31 - suffix.Length) : name) + suffix;
        }
        return candidate;
    }
}
