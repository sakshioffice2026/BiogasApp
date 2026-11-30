using System.Globalization;
using System.Security;
using System.Text;

namespace BiogasApp.Epc.Business.Drawing;

// SVG preview of the PFD. Uses the same layout and routing rules as EpcPfdDxfWriter
// (drawing coordinates are Y up and are flipped when written to SVG).
public static class EpcPfdSvgWriter
{
    private const double ColStep = 110.0;
    private const double RowStep = 75.0;
    private const double BoxW = 56.0;
    private const double BoxH = 26.0;
    private const double CircleR = 17.0;
    private const double ExitLen = 45.0;
    private const double ExitUp = 28.0;

    private const double LegendStep = 95.0;
    private const double TitleWidth = 170.0;
    private const double TitleLabelWidth = 40.0;
    private const double TitleRowH = 7.0;
    private const double TitleHeadH = 9.0;
    private const int TitleRowCount = 5;

    private const string Ink = "#1f2933";

    private enum Anchor
    {
        Start,
        Middle
    }

    private readonly record struct Pt(double X, double Y);

    private sealed class Box
    {
        public double Cx { get; set; }
        public double Cy { get; set; }
        public double Hw { get; set; }
        public double Hh { get; set; }
        public double Left => Cx - Hw;
        public double Right => Cx + Hw;
        public double Top => Cy + Hh;
        public double Bottom => Cy - Hh;
    }

    public static string Write(EpcPfdModel model, DateTime date)
    {
        if (model.Nodes.Count == 0)
        {
            return EmptySvg();
        }

        var boxes = new Dictionary<string, Box>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in model.Nodes)
        {
            var circle = node.Shape == EpcPfdShape.Clarifier;
            boxes[node.Tag] = new Box
            {
                Cx = node.Column * ColStep,
                Cy = -node.Row * RowStep,
                Hw = circle ? CircleR : BoxW / 2.0,
                Hh = circle ? CircleR : BoxH / 2.0
            };
        }

        double minX = boxes.Values.Min(b => b.Left) - ExitLen - 10;
        double maxX = boxes.Values.Max(b => b.Right) + ExitLen + 30;
        double minY = boxes.Values.Min(b => b.Bottom) - 70;
        double maxY = boxes.Values.Max(b => b.Top) + 45;
        double midX = (minX + maxX) / 2.0;

        var legendY = minY - 8;
        var titleTop = legendY - 12;
        var titleHeight = TitleHeadH + TitleRowCount * TitleRowH + TitleRowH;
        var kindCount = model.Streams.Select(s => s.Kind).Distinct().Count();

        var viewLeft = minX - 8;
        var viewRight = Math.Max(maxX, minX + Math.Max(kindCount * LegendStep, TitleWidth)) + 8;
        var viewTop = maxY + 20;
        var viewBottom = titleTop - titleHeight - 8;
        var width = viewRight - viewLeft;
        var height = viewTop - viewBottom;

        var sb = new StringBuilder();
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" class=\"pfd-svg\" ");
        sb.Append($"viewBox=\"{F(viewLeft)} {F(-viewTop)} {F(width)} {F(height)}\" ");
        sb.Append("preserveAspectRatio=\"xMidYMid meet\" width=\"100%\" ");
        sb.Append("font-family=\"Arial, Helvetica, sans-serif\">");
        sb.Append($"<rect x=\"{F(viewLeft)}\" y=\"{F(-viewTop)}\" width=\"{F(width)}\" height=\"{F(height)}\" fill=\"#ffffff\"/>");

        foreach (var node in model.Nodes)
        {
            DrawNode(sb, node, boxes[node.Tag]);
        }

        DrawStreams(sb, model, boxes);

        AddText(sb, "PROCESS FLOW DIAGRAM - NOT TO SCALE", midX, maxY + 10, 5.0, Anchor.Middle);

        DrawLegend(sb, model, minX, legendY);
        DrawTitleBlock(sb, model, date, minX, titleTop);

        sb.Append("</svg>");
        return sb.ToString();
    }

    private static string EmptySvg() =>
        "<svg xmlns=\"http://www.w3.org/2000/svg\" class=\"pfd-svg\" viewBox=\"0 0 200 40\" width=\"100%\">" +
        "<text x=\"100\" y=\"22\" font-size=\"7\" text-anchor=\"middle\" fill=\"#6b7280\">No equipment to draw.</text></svg>";

    private static void DrawStreams(StringBuilder sb, EpcPfdModel model, Dictionary<string, Box> boxes)
    {
        var rightFree = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in model.Nodes)
        {
            var box = boxes[node.Tag];
            var blocked = false;
            foreach (var s in model.Streams)
            {
                if (!string.Equals(s.FromTag, node.Tag, StringComparison.OrdinalIgnoreCase)) continue;
                if (s.ToTag is null) continue;
                if (!boxes.TryGetValue(s.ToTag, out var target)) continue;
                if (target.Cx > box.Cx + 1 && Math.Abs(target.Cy - box.Cy) < 1)
                {
                    blocked = true;
                    break;
                }
            }

            rightFree[node.Tag] = !blocked;
        }

        var externalSlot = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var recycleIndex = 0;

        foreach (var s in model.Streams)
        {
            Box? from = null;
            Box? to = null;
            if (s.FromTag is not null) boxes.TryGetValue(s.FromTag, out from);
            if (s.ToTag is not null) boxes.TryGetValue(s.ToTag, out to);
            if (from is null && to is null) continue;

            var slot = 0;
            if (from is not null && to is null)
            {
                externalSlot.TryGetValue(s.FromTag!, out slot);
                externalSlot[s.FromTag!] = slot + 1;
            }

            double offset = 0;
            double drop = 0;
            if (s.Kind == EpcPfdStreamKind.Sludge)
            {
                offset = 12;
            }
            else if (s.Kind == EpcPfdStreamKind.Recycle)
            {
                offset = -(12 + 8 * recycleIndex);
                drop = 6 * recycleIndex;
                recycleIndex++;
            }

            var free = from is not null && rightFree.TryGetValue(s.FromTag!, out var f) && f;
            var path = Route(from, to, free, slot, offset, drop);
            DrawStream(sb, s, path);
        }
    }

    private static List<Pt> Route(Box? from, Box? to, bool rightFree, int slot, double off, double drop)
    {
        if (from is null && to is not null)
        {
            return new List<Pt> { new(to.Left - ExitLen, to.Cy), new(to.Left, to.Cy) };
        }

        if (from is not null && to is null)
        {
            if (rightFree && slot == 0)
            {
                return new List<Pt> { new(from.Right, from.Cy), new(from.Right + ExitLen, from.Cy) };
            }

            var k = rightFree ? slot - 1 : slot;
            var x = Math.Min(from.Cx + 14 + 12 * k, from.Right - 2);
            var up = from.Cy > -1;
            var y0 = up ? from.Top : from.Bottom;
            var y1 = up ? y0 + ExitUp : y0 - ExitUp;
            return new List<Pt> { new(x, y0), new(x, y1) };
        }

        var a = from!;
        var b = to!;

        if (Math.Abs(a.Cy - b.Cy) < 1)
        {
            return b.Cx >= a.Cx
                ? new List<Pt> { new(a.Right, a.Cy), new(b.Left, b.Cy) }
                : new List<Pt> { new(a.Left, a.Cy), new(b.Right, b.Cy) };
        }

        var sameColumn = Math.Abs(a.Cx - b.Cx) < 1;

        if (b.Cy < a.Cy)
        {
            var x = a.Cx + off;
            if (sameColumn)
            {
                return new List<Pt> { new(x, a.Bottom), new(x, b.Top) };
            }

            var endX = b.Cx > a.Cx ? b.Left : b.Right;
            return new List<Pt> { new(x, a.Bottom), new(x, b.Cy), new(endX, b.Cy) };
        }

        if (sameColumn)
        {
            var x = a.Cx + off;
            return new List<Pt> { new(x, a.Top), new(x, b.Bottom) };
        }

        var x0 = a.Cx + off;
        var xt = b.Cx + off;
        var yDrop = a.Bottom - 22 - drop;
        return new List<Pt>
        {
            new(x0, a.Bottom), new(x0, yDrop), new(xt, yDrop), new(xt, b.Bottom)
        };
    }

    private static void DrawStream(StringBuilder sb, EpcPfdStream s, List<Pt> path)
    {
        var style = Style(s.Kind);
        var points = string.Join(" ", path.Select(p => $"{F(p.X)},{F(-p.Y)}"));

        sb.Append($"<polyline points=\"{points}\" fill=\"none\" stroke=\"{style.Color}\" stroke-width=\"0.7\"");
        if (style.Dashed) sb.Append(" stroke-dasharray=\"4 2\"");
        sb.Append("/>");

        if (path.Count >= 2)
        {
            Arrow(sb, style.Color, path[^2], path[^1]);
        }

        var best = 0;
        var bestLen = -1.0;
        for (var i = 0; i < path.Count - 1; i++)
        {
            var len = Math.Abs(path[i + 1].X - path[i].X) + Math.Abs(path[i + 1].Y - path[i].Y);
            if (len > bestLen)
            {
                bestLen = len;
                best = i;
            }
        }

        var p1 = path[best];
        var p2 = path[best + 1];
        var mx = (p1.X + p2.X) / 2.0;
        var my = (p1.Y + p2.Y) / 2.0;
        var horizontal = Math.Abs(p2.X - p1.X) >= Math.Abs(p2.Y - p1.Y);

        var info = s.StreamNo;
        if (s.FlowM3PerDay is > 0)
        {
            info += "  " + s.FlowM3PerDay.Value.ToString("0.#", CultureInfo.InvariantCulture) + " m3/d";
        }

        if (horizontal)
        {
            if (!string.IsNullOrWhiteSpace(s.Label))
            {
                AddText(sb, s.Label, mx, my + 5.5, 1.8, Anchor.Middle);
            }

            AddText(sb, info, mx, my + 2.5, 1.8, Anchor.Middle);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(s.Label))
            {
                AddText(sb, s.Label, mx + 2, my + 2, 1.8, Anchor.Start);
            }

            AddText(sb, info, mx + 2, my - 1.5, 1.8, Anchor.Start);
        }
    }

    private static void Arrow(StringBuilder sb, string color, Pt from, Pt to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-6) return;

        dx /= len;
        dy /= len;

        var bx = to.X - dx * 3.0;
        var by = to.Y - dy * 3.0;
        var px = -dy * 1.2;
        var py = dx * 1.2;

        sb.Append($"<polygon points=\"{F(to.X)},{F(-to.Y)} {F(bx + px)},{F(-(by + py))} {F(bx - px)},{F(-(by - py))}\" ");
        sb.Append($"fill=\"{color}\"/>");
    }

    private static void DrawNode(StringBuilder sb, EpcPfdNode node, Box b)
    {
        sb.Append($"<g class=\"pfd-node\" data-tag=\"{Esc(node.Tag)}\">");
        sb.Append($"<title>{Esc(string.Join("\n", node.Notes))}</title>");

        switch (node.Shape)
        {
            case EpcPfdShape.Clarifier:
                Circle(sb, b.Cx, b.Cy, CircleR);
                break;

            case EpcPfdShape.Membrane:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Rect(sb, b.Left + 4, b.Bottom + 4, b.Right - 4, b.Top - 4);
                break;

            case EpcPfdShape.Vessel:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Line(sb, Ink, b.Left, b.Top - 5, b.Right, b.Top - 5);
                break;

            case EpcPfdShape.Filter:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Line(sb, Ink, b.Left, b.Bottom + 4, b.Right, b.Bottom + 4);
                Line(sb, Ink, b.Left, b.Bottom + 7, b.Right, b.Bottom + 7);
                break;

            case EpcPfdShape.Evaporator:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Line(sb, Ink, b.Left, b.Top - 4, b.Right, b.Top - 4);
                Line(sb, Ink, b.Left, b.Bottom + 4, b.Right, b.Bottom + 4);
                break;

            case EpcPfdShape.Reactor:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Line(sb, Ink, b.Left + 6, b.Bottom, b.Left + 6, b.Top);
                Line(sb, Ink, b.Right - 6, b.Bottom, b.Right - 6, b.Top);
                break;

            case EpcPfdShape.DosingSkid:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                Circle(sb, b.Left + 7, b.Cy, 3.5);
                break;

            default:
                Rect(sb, b.Left, b.Bottom, b.Right, b.Top);
                break;
        }

        var wrap = node.Shape == EpcPfdShape.Clarifier ? 16 : 24;
        var lines = new List<(string Text, double H)> { (node.Tag.ToUpperInvariant(), 2.6) };
        foreach (var l in Wrap(node.Name.ToUpperInvariant(), wrap))
        {
            lines.Add((l, 2.0));
        }

        const double step = 4.2;
        var y = b.Cy + (lines.Count - 1) * step / 2.0;
        foreach (var (text, h) in lines)
        {
            AddText(sb, text, b.Cx, y, h, Anchor.Middle);
            y -= step;
        }

        var noteY = b.Bottom - 3.5;
        foreach (var note in node.Notes.Take(3))
        {
            var t = note.Length > 38 ? note[..36] + ".." : note;
            AddText(sb, t, b.Cx, noteY, 1.5, Anchor.Middle);
            noteY -= 2.6;
        }

        sb.Append("</g>");
    }

    private static void DrawLegend(StringBuilder sb, EpcPfdModel model, double x, double y)
    {
        var cursor = x;
        foreach (var kind in model.Streams.Select(s => s.Kind).Distinct())
        {
            var style = Style(kind);
            Line(sb, style.Color, cursor, y, cursor + 18, y, style.Dashed);
            AddText(sb, style.Text, cursor + 21, y, 2.0, Anchor.Start);
            cursor += LegendStep;
        }
    }

    private static void DrawTitleBlock(StringBuilder sb, EpcPfdModel model, DateTime date, double x, double top)
    {
        var rows = new List<(string Label, string Value)>
        {
            ("PROJECT", model.ProjectName),
            ("CLIENT", model.ClientName),
            ("PLANT TYPE", model.PlantType.ToString().ToUpperInvariant()),
            ("DRAWING NO / REV", $"{model.DrawingNo} / R{model.RevisionNo}"),
            ("DATE", date.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture).ToUpperInvariant())
        };

        var total = TitleHeadH + rows.Count * TitleRowH + TitleRowH;
        var bottom = top - total;

        Rect(sb, x, bottom, x + TitleWidth, top);

        var cursor = top - TitleHeadH;
        AddText(sb, model.Title, x + TitleWidth / 2, top - TitleHeadH / 2, 3.5, Anchor.Middle);
        Line(sb, Ink, x, cursor, x + TitleWidth, cursor);

        foreach (var (label, value) in rows)
        {
            var mid = cursor - TitleRowH / 2;
            AddText(sb, label, x + 2, mid, 2.2, Anchor.Start);
            AddText(sb, value, x + TitleLabelWidth + 2, mid, 2.2, Anchor.Start);
            cursor -= TitleRowH;
            Line(sb, Ink, x, cursor, x + TitleWidth, cursor);
        }

        Line(sb, Ink, x + TitleLabelWidth, top - TitleHeadH, x + TitleLabelWidth, cursor);
        AddText(sb, EpcPfdDxfWriter.Disclaimer, x + 2, cursor - TitleRowH / 2, 1.8, Anchor.Start);
    }

    private static (string Color, bool Dashed, string Text) Style(EpcPfdStreamKind kind) => kind switch
    {
        EpcPfdStreamKind.Raw => ("#6e3700", false, "RAW WASTEWATER"),
        EpcPfdStreamKind.Process => ("#000096", false, "PROCESS WATER"),
        EpcPfdStreamKind.Treated => ("#00823c", false, "TREATED WATER"),
        EpcPfdStreamKind.Sludge => ("#5c3d1e", false, "SLUDGE"),
        EpcPfdStreamKind.Reject => ("#be2828", false, "REJECT"),
        EpcPfdStreamKind.Chemical => ("#aa00aa", true, "CHEMICAL"),
        EpcPfdStreamKind.Air => ("#0096aa", true, "AIR"),
        EpcPfdStreamKind.Recycle => ("#4263eb", true, "RECYCLE"),
        EpcPfdStreamKind.Cake => ("#646464", false, "CAKE / SOLIDS"),
        EpcPfdStreamKind.Steam => ("#868e96", true, "STEAM"),
        EpcPfdStreamKind.Brine => ("#d9822b", false, "BRINE / CONCENTRATE"),
        _ => ("#000096", false, "PROCESS WATER")
    };

    private static List<string> Wrap(string text, int max)
    {
        var result = new List<string>();
        var current = string.Empty;

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length == 0)
            {
                current = word;
            }
            else if (current.Length + 1 + word.Length <= max)
            {
                current += " " + word;
            }
            else
            {
                result.Add(current);
                current = word;
            }
        }

        if (current.Length > 0)
        {
            result.Add(current);
        }

        return result;
    }

    private static void Rect(StringBuilder sb, double left, double bottom, double right, double top)
    {
        sb.Append($"<rect x=\"{F(left)}\" y=\"{F(-top)}\" width=\"{F(right - left)}\" height=\"{F(top - bottom)}\" ");
        sb.Append($"fill=\"none\" stroke=\"{Ink}\" stroke-width=\"0.8\"/>");
    }

    private static void Circle(StringBuilder sb, double cx, double cy, double r)
    {
        sb.Append($"<circle cx=\"{F(cx)}\" cy=\"{F(-cy)}\" r=\"{F(r)}\" fill=\"none\" stroke=\"{Ink}\" stroke-width=\"0.8\"/>");
    }

    private static void Line(StringBuilder sb, string color, double x1, double y1, double x2, double y2, bool dashed = false)
    {
        sb.Append($"<line x1=\"{F(x1)}\" y1=\"{F(-y1)}\" x2=\"{F(x2)}\" y2=\"{F(-y2)}\" stroke=\"{color}\" stroke-width=\"0.6\"");
        if (dashed) sb.Append(" stroke-dasharray=\"4 2\"");
        sb.Append("/>");
    }

    // DXF text height is the capital height, so the SVG font size is scaled up to match.
    private static void AddText(StringBuilder sb, string value, double x, double y, double height, Anchor anchor)
    {
        sb.Append($"<text x=\"{F(x)}\" y=\"{F(-y)}\" font-size=\"{F(height * 1.3)}\" fill=\"{Ink}\" ");
        sb.Append($"text-anchor=\"{(anchor == Anchor.Middle ? "middle" : "start")}\" dominant-baseline=\"central\">");
        sb.Append(Esc(value));
        sb.Append("</text>");
    }

    private static string Esc(string? value) => SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;

    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}