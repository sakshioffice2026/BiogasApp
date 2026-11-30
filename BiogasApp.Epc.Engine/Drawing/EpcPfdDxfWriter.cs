using System.Globalization;
using BiogasApp.Epc.Engine.Drawing;
using netDxf;
using netDxf.Entities;
using netDxf.Tables;
using netDxf.Units;

namespace BiogasApp.Epc.Business.Drawing;

public static class EpcPfdDxfWriter
{
    public const string Disclaimer =
        "DRAFT PFD - FOR PROPOSAL USE ONLY. VERIFY WITH A QUALIFIED ENGINEER.";

    private const double ColStep = 110.0;
    private const double RowStep = 75.0;
    private const double BoxW = 56.0;
    private const double BoxH = 26.0;
    private const double CircleR = 17.0;
    private const double ExitLen = 45.0;
    private const double ExitUp = 28.0;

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

    public static byte[] Write(EpcPfdModel model, DateTime date)
    {
        var doc = new DxfDocument();
        doc.DrawingVariables.InsUnits = DrawingUnits.Millimeters;
        CreateLayers(doc);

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

        foreach (var node in model.Nodes)
        {
            DrawNode(doc, node, boxes[node.Tag]);
        }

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
            DrawStream(doc, s, path);
        }

        double minX = boxes.Values.Min(b => b.Left) - ExitLen - 10;
        double maxX = boxes.Values.Max(b => b.Right) + ExitLen + 30;
        double minY = boxes.Values.Min(b => b.Bottom) - 70;
        double maxY = boxes.Values.Max(b => b.Top) + 45;
        double midX = (minX + maxX) / 2.0;

        AddText(doc, "TEXT", "PROCESS FLOW DIAGRAM - NOT TO SCALE", midX, maxY + 10, 5.0, TextAlignment.MiddleCenter);

        var legendY = minY - 8;
        DrawLegend(doc, model, minX, legendY);
        DrawTitleBlock(doc, model, date, minX, legendY - 12);

        using var ms = new MemoryStream();
        if (!doc.Save(ms)) throw new InvalidOperationException("DXF save failed.");
        return ms.ToArray();
    }

    private static List<Vector2> Route(Box? from, Box? to, bool rightFree, int slot, double off, double drop)
    {
        if (from is null && to is not null)
        {
            return new List<Vector2> { new(to.Left - ExitLen, to.Cy), new(to.Left, to.Cy) };
        }

        if (from is not null && to is null)
        {
            if (rightFree && slot == 0)
            {
                return new List<Vector2> { new(from.Right, from.Cy), new(from.Right + ExitLen, from.Cy) };
            }

            var k = rightFree ? slot - 1 : slot;
            var x = Math.Min(from.Cx + 14 + 12 * k, from.Right - 2);
            var up = from.Cy > -1;
            var y0 = up ? from.Top : from.Bottom;
            var y1 = up ? y0 + ExitUp : y0 - ExitUp;
            return new List<Vector2> { new(x, y0), new(x, y1) };
        }

        var a = from!;
        var b = to!;

        if (Math.Abs(a.Cy - b.Cy) < 1)
        {
            return b.Cx >= a.Cx
                ? new List<Vector2> { new(a.Right, a.Cy), new(b.Left, b.Cy) }
                : new List<Vector2> { new(a.Left, a.Cy), new(b.Right, b.Cy) };
        }

        var sameColumn = Math.Abs(a.Cx - b.Cx) < 1;

        if (b.Cy < a.Cy)
        {
            var x = a.Cx + off;
            if (sameColumn)
            {
                return new List<Vector2> { new(x, a.Bottom), new(x, b.Top) };
            }

            var endX = b.Cx > a.Cx ? b.Left : b.Right;
            return new List<Vector2> { new(x, a.Bottom), new(x, b.Cy), new(endX, b.Cy) };
        }

        if (sameColumn)
        {
            var x = a.Cx + off;
            return new List<Vector2> { new(x, a.Top), new(x, b.Bottom) };
        }

        var x0 = a.Cx + off;
        var xt = b.Cx + off;
        var yDrop = a.Bottom - 22 - drop;
        return new List<Vector2>
        {
            new(x0, a.Bottom), new(x0, yDrop), new(xt, yDrop), new(xt, b.Bottom)
        };
    }

    private static void DrawStream(DxfDocument doc, EpcPfdStream s, List<Vector2> path)
    {
        var layer = Style(s.Kind).Layer;

        for (var i = 0; i < path.Count - 1; i++)
        {
            AddLine(doc, layer, path[i].X, path[i].Y, path[i + 1].X, path[i + 1].Y);
        }

        if (path.Count >= 2)
        {
            Arrow(doc, layer, path[^2], path[^1]);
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
                AddText(doc, "TEXT", s.Label, mx, my + 5.5, 1.8, TextAlignment.MiddleCenter);
            }

            AddText(doc, "TEXT", info, mx, my + 2.5, 1.8, TextAlignment.MiddleCenter);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(s.Label))
            {
                AddText(doc, "TEXT", s.Label, mx + 2, my + 2, 1.8, TextAlignment.MiddleLeft);
            }

            AddText(doc, "TEXT", info, mx + 2, my - 1.5, 1.8, TextAlignment.MiddleLeft);
        }
    }

    private static void Arrow(DxfDocument doc, string layer, Vector2 from, Vector2 to)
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

        AddLine(doc, layer, to.X, to.Y, bx + px, by + py);
        AddLine(doc, layer, to.X, to.Y, bx - px, by - py);
    }

    private static void DrawNode(DxfDocument doc, EpcPfdNode node, Box b)
    {
        switch (node.Shape)
        {
            case EpcPfdShape.Clarifier:
                Add(doc, "BOX", new Circle(new Vector2(b.Cx, b.Cy), CircleR));
                break;

            case EpcPfdShape.Membrane:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                Rect(doc, b.Left + 4, b.Bottom + 4, b.Right - 4, b.Top - 4);
                break;

            case EpcPfdShape.Vessel:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                AddLine(doc, "BOX", b.Left, b.Top - 5, b.Right, b.Top - 5);
                break;

            case EpcPfdShape.Filter:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                AddLine(doc, "BOX", b.Left, b.Bottom + 4, b.Right, b.Bottom + 4);
                AddLine(doc, "BOX", b.Left, b.Bottom + 7, b.Right, b.Bottom + 7);
                break;

            case EpcPfdShape.Evaporator:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                AddLine(doc, "BOX", b.Left, b.Top - 4, b.Right, b.Top - 4);
                AddLine(doc, "BOX", b.Left, b.Bottom + 4, b.Right, b.Bottom + 4);
                break;

            case EpcPfdShape.Reactor:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                AddLine(doc, "BOX", b.Left + 6, b.Bottom, b.Left + 6, b.Top);
                AddLine(doc, "BOX", b.Right - 6, b.Bottom, b.Right - 6, b.Top);
                break;

            case EpcPfdShape.DosingSkid:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
                Add(doc, "BOX", new Circle(new Vector2(b.Left + 7, b.Cy), 3.5));
                break;

            default:
                Rect(doc, b.Left, b.Bottom, b.Right, b.Top);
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
            AddText(doc, "TEXT", text, b.Cx, y, h, TextAlignment.MiddleCenter);
            y -= step;
        }

        var noteY = b.Bottom - 3.5;
        foreach (var note in node.Notes.Take(3))
        {
            var t = note.Length > 38 ? note[..36] + ".." : note;
            AddText(doc, "TEXT", t, b.Cx, noteY, 1.5, TextAlignment.MiddleCenter);
            noteY -= 2.6;
        }
    }

    private static void DrawLegend(DxfDocument doc, EpcPfdModel model, double x, double y)
    {
        var cursor = x;
        foreach (var kind in model.Streams.Select(s => s.Kind).Distinct())
        {
            var style = Style(kind);
            AddLine(doc, style.Layer, cursor, y, cursor + 18, y);
            AddText(doc, "TEXT", style.Text, cursor + 21, y, 2.0, TextAlignment.MiddleLeft);
            cursor += 95;
        }
    }

    private static void DrawTitleBlock(DxfDocument doc, EpcPfdModel model, DateTime date, double x, double top)
    {
        const double width = 170.0;
        const double labelWidth = 40.0;
        const double rowH = 7.0;
        const double titleH = 9.0;

        var rows = new List<(string Label, string Value)>
        {
            ("PROJECT", model.ProjectName),
            ("CLIENT", model.ClientName),
            ("PLANT TYPE", model.PlantType.ToString().ToUpperInvariant()),
            ("DRAWING NO / REV", $"{model.DrawingNo} / R{model.RevisionNo}"),
            ("DATE", date.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture).ToUpperInvariant())
        };

        var total = titleH + rows.Count * rowH + rowH;
        var bottom = top - total;

        Add(doc, "TITLE", new Polyline2D(new List<Vector2>
        {
            new(x, bottom), new(x + width, bottom), new(x + width, top), new(x, top)
        }, true));

        var cursor = top - titleH;
        AddText(doc, "TITLE", model.Title, x + width / 2, top - titleH / 2, 3.5, TextAlignment.MiddleCenter);
        AddLine(doc, "TITLE", x, cursor, x + width, cursor);

        foreach (var (label, value) in rows)
        {
            var mid = cursor - rowH / 2;
            AddText(doc, "TITLE", label, x + 2, mid, 2.2, TextAlignment.MiddleLeft);
            AddText(doc, "TITLE", value, x + labelWidth + 2, mid, 2.2, TextAlignment.MiddleLeft);
            cursor -= rowH;
            AddLine(doc, "TITLE", x, cursor, x + width, cursor);
        }

        AddLine(doc, "TITLE", x + labelWidth, top - titleH, x + labelWidth, cursor);
        AddText(doc, "TITLE", Disclaimer, x + 2, cursor - rowH / 2, 1.8, TextAlignment.MiddleLeft);
    }

    private static void CreateLayers(DxfDocument doc)
    {
        doc.Layers.Add(new Layer("BOX") { Color = new AciColor(7), Lineweight = Lineweight.W70 });
        doc.Layers.Add(new Layer("TEXT") { Color = new AciColor(7) });
        doc.Layers.Add(new Layer("TITLE") { Color = new AciColor(7) });

        foreach (var kind in Enum.GetValues<EpcPfdStreamKind>())
        {
            var style = Style(kind);
            var layer = new Layer(style.Layer) { Color = style.Color, Lineweight = Lineweight.W50 };
            if (style.Dashed)
            {
                layer.Linetype = Linetype.Dashed;
            }

            doc.Layers.Add(layer);
        }
    }

    private static (string Layer, AciColor Color, bool Dashed, string Text) Style(EpcPfdStreamKind kind) => kind switch
    {
        EpcPfdStreamKind.Raw => ("PFD_RAW", new AciColor(110, 55, 0), false, "RAW WASTEWATER"),
        EpcPfdStreamKind.Process => ("PFD_PROCESS", new AciColor(0, 0, 150), false, "PROCESS WATER"),
        EpcPfdStreamKind.Treated => ("PFD_TREATED", new AciColor(0, 130, 60), false, "TREATED WATER"),
        EpcPfdStreamKind.Sludge => ("PFD_SLUDGE", new AciColor(92, 61, 30), false, "SLUDGE"),
        EpcPfdStreamKind.Reject => ("PFD_REJECT", new AciColor(190, 40, 40), false, "REJECT"),
        EpcPfdStreamKind.Chemical => ("PFD_CHEMICAL", new AciColor(170, 0, 170), true, "CHEMICAL"),
        EpcPfdStreamKind.Air => ("PFD_AIR", new AciColor(0, 150, 170), true, "AIR"),
        EpcPfdStreamKind.Recycle => ("PFD_RECYCLE", new AciColor(66, 99, 235), true, "RECYCLE"),
        EpcPfdStreamKind.Cake => ("PFD_CAKE", new AciColor(100, 100, 100), false, "CAKE / SOLIDS"),
        EpcPfdStreamKind.Steam => ("PFD_STEAM", new AciColor(134, 142, 150), true, "STEAM"),
        EpcPfdStreamKind.Brine => ("PFD_BRINE", new AciColor(217, 130, 43), false, "BRINE / CONCENTRATE"),
        _ => ("PFD_PROCESS", new AciColor(0, 0, 150), false, "PROCESS WATER")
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

    private static void Rect(DxfDocument doc, double left, double bottom, double right, double top)
    {
        Add(doc, "BOX", new Polyline2D(new List<Vector2>
        {
            new(left, bottom), new(right, bottom), new(right, top), new(left, top)
        }, true));
    }

    private static void Add(DxfDocument doc, string layerName, EntityObject entity)
    {
        entity.Layer = doc.Layers[layerName];
        doc.Entities.Add(entity);
    }

    private static void AddLine(DxfDocument doc, string layerName, double x1, double y1, double x2, double y2)
    {
        Add(doc, layerName, new Line(new Vector2(x1, y1), new Vector2(x2, y2)));
    }

    private static void AddText(DxfDocument doc, string layerName, string value,
        double x, double y, double height, TextAlignment alignment)
    {
        Add(doc, layerName, new Text(value, new Vector2(x, y), height) { Alignment = alignment });
    }
}
